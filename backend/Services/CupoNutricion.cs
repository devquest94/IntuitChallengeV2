using System.Globalization;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public sealed class CupoNutricion(AppDbContext db)
{
    private const int MaximoAnual = 6;
    private const int MaximoMensual = 1;
    private static readonly CompareInfo Comparador = CultureInfo.GetCultureInfo("es-AR").CompareInfo;

    internal static bool Aplica(string especialidad, ModalidadConsulta modalidad) =>
        modalidad == ModalidadConsulta.Presencial && EsNutricion(especialidad);

    internal async Task<Falla?> ValidarReservaAsync(int afiliadoId, DateTime fecha, CancellationToken ct)
    {
        var inicioAnio = new DateTime(fecha.Year, 1, 1);
        var inicioMes = new DateTime(fecha.Year, fecha.Month, 1);
        // Un turno pendiente o confirmado ya ocupa lugar, aunque la atención todavía no se registró.
        var consultasDelAnio = (await ConsultasPresencialesAsync(inicioAnio, ct))
            .Where(c => c.AfiliadoId == afiliadoId &&
                (c.Estado == EstadoConsulta.Pendiente ||
                 c.Estado == EstadoConsulta.Confirmado ||
                 c.Estado == EstadoConsulta.Atendido));

        if (await consultasDelAnio.CountAsync(ct) >= MaximoAnual)
        {
            return new(TipoFalla.Conflicto, "CUPO_ANUAL_AGOTADO",
                $"El afiliado ya tiene ocupado el cupo de {MaximoAnual} consultas de nutrición presencial de {fecha.Year}.",
                inicioAnio.ToString("yyyy", CultureInfo.InvariantCulture));
        }

        var finMes = inicioMes.AddMonths(1);
        if (await consultasDelAnio.CountAsync(c => c.FechaHora >= inicioMes && c.FechaHora < finMes, ct) >= MaximoMensual)
        {
            return new(TipoFalla.Conflicto, "CUPO_MENSUAL_AGOTADO",
                "El afiliado ya tiene una consulta de nutrición presencial que ocupa el cupo del mes. Elegí otro mes.",
                inicioMes.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        }

        return null;
    }

    internal async Task<Dictionary<int, int>> ObtenerAtendidasAsync(int anio, int? afiliadoId, CancellationToken ct)
    {
        var consultas = await ConsultasPresencialesAsync(new DateTime(anio, 1, 1), ct);
        return await consultas
            .Where(c => c.Estado == EstadoConsulta.Atendido && c.AfiliadoId.HasValue &&
                (afiliadoId == null || c.AfiliadoId == afiliadoId))
            .GroupBy(c => c.AfiliadoId!.Value)
            .Select(grupo => new { Id = grupo.Key, Cantidad = grupo.Count() })
            .ToDictionaryAsync(grupo => grupo.Id, grupo => grupo.Cantidad, ct);
    }

    private async Task<IQueryable<Consulta>> ConsultasPresencialesAsync(DateTime inicioAnio, CancellationToken ct)
    {
        var catalogo = await db.Profesionales
            .Select(p => new { p.Id, p.Especialidad })
            .ToListAsync(ct);
        var nutricionistas = catalogo.Where(p => EsNutricion(p.Especialidad)).Select(p => p.Id).ToArray();
        var finAnio = inicioAnio.AddYears(1);

        return db.Consultas.AsNoTracking().Where(c =>
            c.FechaHora >= inicioAnio && c.FechaHora < finAnio &&
            c.Modalidad == ModalidadConsulta.Presencial && nutricionistas.Contains(c.ProfesionalId));
    }

    private static bool EsNutricion(string especialidad) =>
        Comparador.Compare(especialidad.Trim(), "Nutrición", CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
}
