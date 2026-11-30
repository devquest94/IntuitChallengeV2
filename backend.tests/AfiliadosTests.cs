using System.Net;
using System.Net.Http.Json;
using static ConsultasPlan.Tests.AplicacionDePrueba;

namespace ConsultasPlan.Tests;

public sealed class AfiliadosTests
{
    private static object Ficha(string dni) => new
    {
        nombreCompleto = "Afiliada de prueba", dni, email = "afiliada@example.test", telefono = "1100000000"
    };

    [Fact]
    public async Task DosAltasSimultaneasDelMismoDniCreanUnaSolaFicha()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var pedidos = new[] { "9100001", "09100001" }
            .Select(dni => cliente.PostAsJsonAsync("/afiliados", Ficha(dni)));
        var respuestas = await Task.WhenAll(pedidos);
        using var alta = Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        using var rechazo = Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("DNI_EN_USO", (await LeerAsync(rechazo, HttpStatusCode.Conflict)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task LaBajaConservaElDniYUnaEdicionRechazadaConservaLosDatos()
    {
        await using var app = new AplicacionDePrueba();
        using var cliente = app.CreateClient();
        var id = await CrearAfiliadoAsync(cliente);
        using var otra = await cliente.PostAsJsonAsync("/afiliados", Ficha("9100001"));
        var otroId = (await LeerAsync(otra, HttpStatusCode.Created)).GetProperty("id").GetInt32();
        using var baja = await cliente.DeleteAsync($"/afiliados/{otroId}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);
        using var edicion = await cliente.PutAsJsonAsync($"/afiliados/{id}", Ficha("09100001"));
        using var nueva = await cliente.PostAsJsonAsync("/afiliados", Ficha("9100001"));
        foreach (var rechazo in new[] { edicion, nueva })
            Assert.Equal("DNI_EN_USO", (await LeerAsync(rechazo, HttpStatusCode.Conflict)).GetProperty("code").GetString());

        using var ficha = await cliente.GetAsync($"/afiliados/{id}");
        Assert.Equal("99000001", (await LeerAsync(ficha, HttpStatusCode.OK)).GetProperty("dni").GetString());
    }
}

