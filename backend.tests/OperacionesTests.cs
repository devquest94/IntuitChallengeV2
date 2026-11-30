using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConsultasPlan.Models;
using static ConsultasPlan.Tests.AplicacionDePrueba;

namespace ConsultasPlan.Tests;

public sealed class OperacionesTests
{
    public static IEnumerable<object[]> MatrizDeEstados()
    {
        var transiciones = new Dictionary<EstadoConsulta, EstadoConsulta[]>
        {
            [EstadoConsulta.Pendiente] = [EstadoConsulta.Pendiente, EstadoConsulta.Confirmado, EstadoConsulta.Cancelado, EstadoConsulta.Atendido, EstadoConsulta.Inasistencia],
            [EstadoConsulta.Confirmado] = [EstadoConsulta.Confirmado, EstadoConsulta.Cancelado, EstadoConsulta.Atendido, EstadoConsulta.Inasistencia],
            [EstadoConsulta.Cancelado] = [EstadoConsulta.Cancelado],
            [EstadoConsulta.Atendido] = [EstadoConsulta.Atendido],
            [EstadoConsulta.Inasistencia] = [EstadoConsulta.Inasistencia]
        };

        foreach (var (origen, permitidos) in transiciones)
        foreach (var destino in Enum.GetValues<EstadoConsulta>())
            yield return [origen, destino, permitidos.Contains(destino)];
    }

    [Theory]
    [MemberData(nameof(MatrizDeEstados))]
    public async Task ElPutRespetaTodasLasTransiciones(EstadoConsulta origen, EstadoConsulta destino, bool permitido)
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var profesional = await app.ProfesionalDeOtraEspecialidadAsync();
        var fecha = destino is EstadoConsulta.Atendido or EstadoConsulta.Inasistencia
            ? AhoraLocal.AddDays(-2)
            : AhoraLocal.AddDays(2);
        var id = await app.InsertarConsultaAsync(afiliado, profesional, fecha, origen);

        using var cambio = await cliente.PutAsJsonAsync($"/consultas/{id}/estado", new { estado = destino.ToString() });
        if (permitido)
        {
            var datos = await LeerAsync(cambio, HttpStatusCode.OK);
            Assert.Equal(destino.ToString(), datos.GetProperty("estado").GetString());
        }
        else
        {
            var datos = await LeerAsync(cambio, HttpStatusCode.Conflict);
            Assert.Equal("TRANSICION_INVALIDA", datos.GetProperty("code").GetString());
        }

        using var consulta = await cliente.GetAsync($"/consultas/{id}");
        var persistido = await LeerAsync(consulta, HttpStatusCode.OK);
        Assert.Equal((permitido ? destino : origen).ToString(), persistido.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task CancelarUsaPost_YValidaElUmbralExactoDe24Horas()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var profesional = await app.ProfesionalDeOtraEspecialidadAsync();
        var fueraDePlazo = await app.InsertarConsultaAsync(afiliado, profesional,
            AhoraLocal.AddHours(24).AddSeconds(-1), EstadoConsulta.Confirmado);
        var justoEnPlazo = await app.InsertarConsultaAsync(afiliado, profesional,
            AhoraLocal.AddHours(24), EstadoConsulta.Confirmado);

        using var rutaAnterior = await cliente.GetAsync($"/consultas/cancelar/{justoEnPlazo}");
        Assert.Equal(HttpStatusCode.NotFound, rutaAnterior.StatusCode);
        using var getNuevo = await cliente.GetAsync($"/consultas/{justoEnPlazo}/cancelacion");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, getNuevo.StatusCode);
        using var lectura = await cliente.GetAsync($"/consultas/{justoEnPlazo}");
        Assert.Equal("Confirmado", (await LeerAsync(lectura, HttpStatusCode.OK)).GetProperty("estado").GetString());

        using var intento = await cliente.PostAsync($"/consultas/{fueraDePlazo}/cancelacion", null);
        Assert.Equal("CANCELACION_FUERA_DE_PLAZO", (await LeerAsync(intento, HttpStatusCode.Conflict)).GetProperty("code").GetString());
        using var cancelar = await cliente.PostAsync($"/consultas/{justoEnPlazo}/cancelacion", null);
        Assert.Equal("Cancelado", (await LeerAsync(cancelar, HttpStatusCode.OK)).GetProperty("estado").GetString());
        using var reintento = await cliente.PostAsync($"/consultas/{justoEnPlazo}/cancelacion", null);
        await LeerAsync(reintento, HttpStatusCode.OK);
    }

    [Fact]
    public async Task AtencionEInasistenciaRechazanConsultasFuturas_TambienMedianteElPut()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var profesional = await app.ProfesionalDeOtraEspecialidadAsync();
        var id = await app.InsertarConsultaAsync(afiliado, profesional, AhoraLocal.AddSeconds(1), EstadoConsulta.Confirmado);

        using var atencion = await cliente.PostAsync($"/consultas/{id}/atencion", null);
        using var inasistencia = await cliente.PostAsync($"/consultas/{id}/inasistencia", null);
        using var estado = await cliente.PutAsJsonAsync($"/consultas/{id}/estado", new { estado = "Inasistencia" });
        foreach (var intento in new[] { atencion, inasistencia, estado })
            Assert.Equal("CONSULTA_FUTURA", (await LeerAsync(intento, HttpStatusCode.Conflict)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task BajaLogicaConservaLaConsultaYEvitaNuevasReservas()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var profesional = await app.ProfesionalDeOtraEspecialidadAsync();
        var id = await app.InsertarConsultaAsync(afiliado, profesional, AhoraLocal.AddDays(-2), EstadoConsulta.Atendido);

        using var actualizar = await cliente.PutAsJsonAsync($"/afiliados/{afiliado}", new
        {
            nombreCompleto = "Afiliado actualizado", dni = "99000001", email = "actualizado@example.test", telefono = "1100000000"
        });
        Assert.Equal("Afiliado actualizado", (await LeerAsync(actualizar, HttpStatusCode.OK)).GetProperty("nombreCompleto").GetString());
        using var baja = await cliente.DeleteAsync($"/afiliados/{afiliado}");
        using var repetirBaja = await cliente.DeleteAsync($"/afiliados/{afiliado}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repetirBaja.StatusCode);

        using var lista = await cliente.GetAsync("/afiliados");
        Assert.DoesNotContain((await LeerAsync(lista, HttpStatusCode.OK)).EnumerateArray(),
            a => a.GetProperty("id").GetInt32() == afiliado);
        using var historial = await cliente.GetAsync($"/consultas/{id}");
        Assert.Equal("Afiliado actualizado", (await LeerAsync(historial, HttpStatusCode.OK))
            .GetProperty("afiliado").GetProperty("nombreCompleto").GetString());
        using var nueva = await AgendarAsync(cliente, afiliado, profesional, AhoraLocal.AddDays(4));
        Assert.Equal("AFILIADO_INACTIVO", (await LeerAsync(nueva, HttpStatusCode.Conflict)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task HistorialAnteriorSinAfiliadoSigueDisponible()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var profesional = await app.ProfesionalDeOtraEspecialidadAsync();
        var id = await app.InsertarConsultaAsync(null, profesional, AhoraLocal.AddDays(-3), EstadoConsulta.Atendido);

        using var historial = await cliente.GetAsync($"/consultas/{id}");
        var datos = await LeerAsync(historial, HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Null, datos.GetProperty("afiliado").ValueKind);
        using var lista = await cliente.GetAsync("/consultas");
        Assert.Contains((await LeerAsync(lista, HttpStatusCode.OK)).EnumerateArray(),
            c => c.GetProperty("id").GetInt32() == id);
    }

    [Fact]
    public async Task AltaDeConsultaValidaFechaModalidadYAfiliadoBloqueado()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var afiliado = await CrearAfiliadoAsync(cliente);
        var profesional = await app.ProfesionalDeOtraEspecialidadAsync();

        using var vencida = await AgendarAsync(cliente, afiliado, profesional, AhoraLocal.AddMinutes(-1));
        Assert.Equal("FECHA_INVALIDA", (await LeerAsync(vencida, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        using var modalidadInvalida = await AgendarAsync(cliente, afiliado, profesional, AhoraLocal.AddDays(5), "Invalida");
        Assert.Equal("DATOS_INVALIDOS", (await LeerAsync(modalidadInvalida, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        using var camposAusentes = await cliente.PostAsJsonAsync("/consultas", new { });
        Assert.Equal("DATOS_INVALIDOS", (await LeerAsync(camposAusentes, HttpStatusCode.BadRequest)).GetProperty("code").GetString());

        using var lista = await cliente.GetAsync("/afiliados");
        var bloqueado = (await LeerAsync(lista, HttpStatusCode.OK)).EnumerateArray()
            .Single(a => a.GetProperty("bloqueado").GetBoolean()).GetProperty("id").GetInt32();
        using var intento = await AgendarAsync(cliente, bloqueado, profesional, AhoraLocal.AddDays(6));
        Assert.Equal("AFILIADO_BLOQUEADO", (await LeerAsync(intento, HttpStatusCode.Conflict)).GetProperty("code").GetString());
    }
}
