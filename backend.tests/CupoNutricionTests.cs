using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConsultasPlan.Models;
using static ConsultasPlan.Tests.AplicacionDePrueba;

namespace ConsultasPlan.Tests;

public sealed class CupoNutricionTests
{
    [Fact]
    public async Task PrimeraReservaEnCadaMes_NoAcumulaMesesYComparteCupoEntreProfesionales()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var nutricion = await app.ProfesionalesDeNutricionAsync();

        using var primera = await AgendarAsync(cliente, afiliado, nutricion[0], new(2026, 8, 22, 11, 0, 0));
        var consulta = await LeerAsync(primera, HttpStatusCode.Created);
        Assert.Equal("Pendiente", consulta.GetProperty("estado").GetString());
        Assert.Equal(consulta.GetProperty("id").GetInt32().ToString(), primera.Headers.Location!.Segments.Last());

        using var segunda = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 8, 25, 10, 0, 0));
        var problema = await LeerAsync(segunda, HttpStatusCode.Conflict);
        Assert.Equal("CUPO_MENSUAL_AGOTADO", Codigo(problema));
        Assert.Equal("2026-08", problema.GetProperty("periodo").GetString());

        using var otroMes = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 9, 25, 10, 0, 0));
        await LeerAsync(otroMes, HttpStatusCode.Created);
    }

    [Fact]
    public async Task SextaReservaPermitida_SeptimaRechazadaYReinicioAlCambiarElAnio()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var nutricion = await app.ProfesionalesDeNutricionAsync();
        var otroProfesional = await app.ProfesionalDeOtraEspecialidadAsync();

        for (var mes = 1; mes <= 5; mes++)
            await app.InsertarConsultaAsync(afiliado, nutricion[0], new(2026, mes, 20, 9, 0, 0), EstadoConsulta.Atendido);

        using var sexta = await AgendarAsync(cliente, afiliado, nutricion[0], new(2026, 12, 31, 23, 45, 0));
        await LeerAsync(sexta, HttpStatusCode.Created);
        using var septima = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 8, 20, 10, 0, 0));
        var problema = await LeerAsync(septima, HttpStatusCode.Conflict);
        Assert.Equal("CUPO_ANUAL_AGOTADO", Codigo(problema));
        Assert.Equal("2026", problema.GetProperty("periodo").GetString());

        using var virtualMismoMes = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 12, 18, 10, 0, 0), "Virtual");
        await LeerAsync(virtualMismoMes, HttpStatusCode.Created);
        using var otraEspecialidad = await AgendarAsync(cliente, afiliado, otroProfesional, new(2026, 12, 18, 10, 0, 0));
        await LeerAsync(otraEspecialidad, HttpStatusCode.Created);
        using var anioSiguiente = await AgendarAsync(cliente, afiliado, nutricion[1], new(2027, 1, 1, 0, 5, 0));
        await LeerAsync(anioSiguiente, HttpStatusCode.Created);
    }

    [Fact]
    public async Task SoloLasAtencionesPresencialesDelAnioSeInformanComoUsadas()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var nutricion = (await app.ProfesionalesDeNutricionAsync())[0];
        await app.InsertarConsultaAsync(afiliado, nutricion, new(2025, 12, 2, 9, 0, 0), EstadoConsulta.Atendido);
        await app.InsertarConsultaAsync(afiliado, nutricion, new(2026, 4, 2, 9, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Virtual);
        await app.InsertarConsultaAsync(afiliado, nutricion, new(2026, 5, 2, 9, 0, 0), EstadoConsulta.Atendido);
        await app.InsertarConsultaAsync(afiliado, nutricion, new(2026, 7, 27, 9, 0, 0), EstadoConsulta.Confirmado);

        using var obtener = await cliente.GetAsync($"/afiliados/{afiliado}");
        Assert.Equal(1, (await LeerAsync(obtener, HttpStatusCode.OK)).GetProperty("consultasUsadas").GetInt32());
        using var agenda = await AgendarAsync(cliente, afiliado, nutricion, new(2026, 7, 28, 10, 0, 0));
        Assert.Equal("CUPO_MENSUAL_AGOTADO", Codigo(await LeerAsync(agenda, HttpStatusCode.Conflict)));
    }

    [Fact]
    public async Task CancelacionEInasistenciaLiberanLaReserva()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var nutricion = await app.ProfesionalesDeNutricionAsync();
        var ausente = await app.InsertarConsultaAsync(afiliado, nutricion[0], new(2026, 7, 1, 10, 0, 0), EstadoConsulta.Confirmado);

        using var antesDeAusencia = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 7, 31, 9, 0, 0));
        Assert.Equal("CUPO_MENSUAL_AGOTADO", Codigo(await LeerAsync(antesDeAusencia, HttpStatusCode.Conflict)));
        using var inasistencia = await cliente.PostAsync($"/consultas/{ausente}/inasistencia", null);
        await LeerAsync(inasistencia, HttpStatusCode.OK);
        using var repetir = await cliente.PostAsync($"/consultas/{ausente}/inasistencia", null);
        await LeerAsync(repetir, HttpStatusCode.OK);

        using var reservar = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 7, 31, 9, 0, 0));
        var reservo = (await LeerAsync(reservar, HttpStatusCode.Created)).GetProperty("id").GetInt32();
        using var cancelar = await cliente.PostAsync($"/consultas/{reservo}/cancelacion", null);
        Assert.Equal("Cancelado", (await LeerAsync(cancelar, HttpStatusCode.OK)).GetProperty("estado").GetString());

        using var reemplazo = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 7, 31, 9, 0, 0));
        await LeerAsync(reemplazo, HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(false, "CUPO_MENSUAL_AGOTADO")]
    [InlineData(true, "CUPO_ANUAL_AGOTADO")]
    public async Task UnaSolaSolicitudSimultaneaPuedeTomarElUltimoCupo(bool ultimoDelAnio, string codigoEsperado)
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var nutricion = await app.ProfesionalesDeNutricionAsync();
        if (ultimoDelAnio)
        {
            for (var mes = 1; mes <= 5; mes++)
                await app.InsertarConsultaAsync(afiliado, nutricion[0], new(2026, mes, 21, 9, 0, 0), EstadoConsulta.Atendido);
        }

        var puerta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pedidos = nutricion.Select((profesional, indice) => Task.Run(async () =>
        {
            await puerta.Task;
            return await AgendarAsync(cliente, afiliado, profesional,
                new(2026, ultimoDelAnio ? 8 + indice : 8, 23, 10 + indice, 0, 0));
        })).ToArray();
        puerta.SetResult();
        var respuestas = await Task.WhenAll(pedidos);
        try
        {
            Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
            var rechazo = Assert.Single(respuestas, r => r.StatusCode != HttpStatusCode.Created);
            Assert.Equal(codigoEsperado, Codigo(await LeerAsync(rechazo, HttpStatusCode.Conflict)));
        }
        finally
        {
            foreach (var respuesta in respuestas) respuesta.Dispose();
        }
    }

    [Fact]
    public async Task OffsetSeNormalizaALaHoraArgentinaAntesDeValidarElMes()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var nutricion = await app.ProfesionalesDeNutricionAsync();
        using var agendaUtc = await AgendarAsync(cliente, afiliado, nutricion[0], new(2026, 9, 1, 1, 30, 0, DateTimeKind.Utc));
        var datos = await LeerAsync(agendaUtc, HttpStatusCode.Created);
        Assert.Equal("2026-08-31T22:30:00", datos.GetProperty("fechaHora").GetString());

        using var horarioUsado = await AgendarAsync(cliente, afiliado, nutricion[0], new(2026, 8, 31, 22, 30, 0), "Virtual");
        Assert.Equal("HORARIO_OCUPADO", Codigo(await LeerAsync(horarioUsado, HttpStatusCode.Conflict)));
        using var otroTurnoEnAgosto = await AgendarAsync(cliente, afiliado, nutricion[1], new(2026, 8, 25, 9, 0, 0));
        Assert.Equal("CUPO_MENSUAL_AGOTADO", Codigo(await LeerAsync(otroTurnoEnAgosto, HttpStatusCode.Conflict)));
    }

    private static string? Codigo(JsonElement problema) => problema.GetProperty("code").GetString();
}
