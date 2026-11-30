using ConsultasPlan.Contratos;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public sealed class AfiliadosService(AppDbContext db, CalendarioConsultas calendario, CupoNutricion cupo)
{
    public async Task<IReadOnlyList<AfiliadoDto>> ListarAsync(CancellationToken ct)
    {
        var afiliados = await Activos().OrderBy(a => a.NombreCompleto).ThenBy(a => a.Id).ToListAsync(ct);
        var atenciones = await cupo.ObtenerAtendidasAsync(calendario.AhoraLocal.Year, null, ct);
        return afiliados.Select(a => Proyectar(a, atenciones.GetValueOrDefault(a.Id))).ToArray();
    }

    public async Task<AfiliadoDto?> ObtenerAsync(int id, CancellationToken ct)
    {
        var afiliado = await Activos().SingleOrDefaultAsync(a => a.Id == id, ct);
        if (afiliado is null)
            return null;

        var atenciones = await cupo.ObtenerAtendidasAsync(calendario.AhoraLocal.Year, id, ct);
        return Proyectar(afiliado, atenciones.GetValueOrDefault(id));
    }

    public async Task<AfiliadoDto> CrearAsync(GuardarAfiliadoRequest request, CancellationToken ct)
    {
        var afiliado = new Afiliado
        {
            NombreCompleto = request.NombreCompleto.Trim(),
            DNI = request.DNI,
            Email = request.Email.Trim(),
            Telefono = request.Telefono.Trim(),
            CreatedAt = calendario.AhoraUtc,
            IsActive = true
        };
        db.Afiliados.Add(afiliado);
        await db.SaveChangesAsync(ct);
        return Proyectar(afiliado, 0);
    }

    public async Task<AfiliadoDto?> ActualizarAsync(int id, GuardarAfiliadoRequest request, CancellationToken ct)
    {
        var nombre = request.NombreCompleto.Trim();
        var email = request.Email.Trim();
        var telefono = request.Telefono.Trim();
        var filas = await Activos().Where(a => a.Id == id).ExecuteUpdateAsync(actualizar => actualizar
            .SetProperty(a => a.NombreCompleto, nombre)
            .SetProperty(a => a.DNI, request.DNI)
            .SetProperty(a => a.Email, email)
            .SetProperty(a => a.Telefono, telefono), ct);

        return filas == 0 ? null : await ObtenerAsync(id, ct);
    }

    public async Task<bool> DarDeBajaAsync(int id, CancellationToken ct)
    {
        // La baja solo cambia la actividad del afiliado. La relación con sus consultas queda intacta.
        var afiliados = db.Afiliados.Where(a => a.Id == id);
        var filas = await afiliados.Where(a => a.IsActive).ExecuteUpdateAsync(
            actualizar => actualizar.SetProperty(a => a.IsActive, false), ct);
        return filas > 0 || await afiliados.AnyAsync(ct);
    }

    private IQueryable<Afiliado> Activos() => db.Afiliados.AsNoTracking().Where(a => a.IsActive);

    private static AfiliadoDto Proyectar(Afiliado a, int atendidas) => new(
        a.Id, a.NombreCompleto, a.DNI, a.Email, a.Telefono, a.Plan, atendidas,
        a.Bloqueado, a.FechaBloqueo, a.CreatedAt, a.IsActive);
}
