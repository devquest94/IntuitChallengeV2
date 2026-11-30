using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConsultasPlan.Tests;

internal sealed class AplicacionDePrueba : WebApplicationFactory<Program>
{
    private readonly DirectoryInfo _carpeta = Directory.CreateTempSubdirectory("consultas-tests-");

    public static DateTime AhoraLocal { get; } = new(2026, 7, 15, 12, 0, 0);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Consultas"] = $"Data Source={Path.Combine(_carpeta.FullName, "pruebas.db")};Default Timeout=5;Pooling=False"
        }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new RelojFijo());
        });
    }

    public async Task<int> InsertarConsultaAsync(
        int? afiliado, int profesional, DateTime fecha, EstadoConsulta estado, ModalidadConsulta modalidad = ModalidadConsulta.Presencial)
    {
        await using var alcance = Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
        var consulta = new Consulta
        {
            AfiliadoId = afiliado, ProfesionalId = profesional, FechaHora = fecha,
            Estado = estado, Modalidad = modalidad, FechaCreacion = fecha.AddDays(-5), Motivo = "Consulta de prueba"
        };
        db.Consultas.Add(consulta);
        await db.SaveChangesAsync();
        return consulta.Id;
    }

    public async Task<int[]> ProfesionalesDeNutricionAsync()
    {
        await using var alcance = Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Profesionales.Where(p => p.Especialidad == "Nutrición").OrderBy(p => p.Id)
            .Select(p => p.Id).ToArrayAsync();
    }

    public async Task<int> ProfesionalDeOtraEspecialidadAsync()
    {
        await using var alcance = Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Profesionales.Where(p => p.Especialidad != "Nutrición").OrderBy(p => p.Id).Select(p => p.Id).FirstAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        _carpeta.Delete(recursive: true);
    }

    public static async Task<JsonElement> LeerAsync(HttpResponseMessage respuesta, HttpStatusCode esperado)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.True(respuesta.StatusCode == esperado,
            $"Esperado {(int)esperado}, recibido {(int)respuesta.StatusCode}. {texto}");
        return JsonSerializer.Deserialize<JsonElement>(texto);
    }

    public static async Task<int> CrearAfiliadoAsync(HttpClient cliente)
    {
        using var respuesta = await cliente.PostAsJsonAsync("/afiliados", new
        {
            nombreCompleto = "Afiliado de prueba", dni = "99000001", email = "prueba@example.test", telefono = "1100000000"
        });
        return (await LeerAsync(respuesta, HttpStatusCode.Created)).GetProperty("id").GetInt32();
    }

    public static Task<HttpResponseMessage> AgendarAsync(
        HttpClient cliente, int afiliado, int profesional, DateTime fecha, string modalidad = "Presencial") =>
        cliente.PostAsJsonAsync("/consultas", new
        {
            afiliadoId = afiliado,
            profesionalId = profesional,
            fechaHora = fecha,
            modalidad,
            motivo = "Consulta de prueba"
        });

    private sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 7, 15, 15, 0, 0, TimeSpan.Zero);
    }
}
