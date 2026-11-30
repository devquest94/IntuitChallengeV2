using ConsultasPlan.Contratos;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public sealed class AfiliadosService(AppDbContext db, CalendarioConsultas calendario, CupoNutricion cupo, EscrituraSqlite escritura)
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

    internal Task<Resultado<AfiliadoDto>> CrearAsync(GuardarAfiliadoRequest request, CancellationToken ct) =>
        escritura.EjecutarAsync(async () =>
        {
            if (await DniEnUsoAsync(request.DNI, null, ct))
                return DniDuplicado();

            var afiliado = new Afiliado { CreatedAt = calendario.AhoraUtc, IsActive = true };
            AsignarDatos(afiliado, request);
            db.Afiliados.Add(afiliado);
            await db.SaveChangesAsync(ct);
            return Resultado<AfiliadoDto>.Exito(Proyectar(afiliado, 0));
        }, ct);

    internal Task<Resultado<AfiliadoDto>> ActualizarAsync(int id, GuardarAfiliadoRequest request, CancellationToken ct) =>
        escritura.EjecutarAsync(async () =>
        {
            var afiliado = await db.Afiliados.SingleOrDefaultAsync(a => a.Id == id && a.IsActive, ct);
            if (afiliado is null)
                return Resultado<AfiliadoDto>.Rechazo(new(TipoFalla.NoEncontrado, "AFILIADO_NO_ENCONTRADO", "Afiliado no encontrado."));

            if (afiliado.DNI != request.DNI && await DniEnUsoAsync(request.DNI, id, ct))
                return DniDuplicado();

            AsignarDatos(afiliado, request);
            await db.SaveChangesAsync(ct);
            var atendidas = await cupo.ObtenerAtendidasAsync(calendario.AhoraLocal.Year, id, ct);
            return Resultado<AfiliadoDto>.Exito(Proyectar(afiliado, atendidas.GetValueOrDefault(id)));
        }, ct);

    private Task<bool> DniEnUsoAsync(string dni, int? excluirId, CancellationToken ct)
    {
        // Un DNI de siete cifras puede venir con un cero adelante. La baja conserva la ficha.
        var ochoCifras = dni.PadLeft(8, '0');
        var sieteCifras = ochoCifras[0] == '0' ? ochoCifras[1..] : null;
        return db.Afiliados.AnyAsync(a => (excluirId == null || a.Id != excluirId) &&
            (a.DNI == ochoCifras || a.DNI == sieteCifras), ct);
    }

    private static Resultado<AfiliadoDto> DniDuplicado() =>
        Resultado<AfiliadoDto>.Rechazo(new(TipoFalla.Conflicto, "DNI_EN_USO", "Ya hay un afiliado registrado con ese DNI."));

    private static void AsignarDatos(Afiliado afiliado, GuardarAfiliadoRequest request)
    {
        afiliado.NombreCompleto = request.NombreCompleto.Trim();
        afiliado.DNI = request.DNI;
        afiliado.Email = request.Email.Trim();
        afiliado.Telefono = request.Telefono.Trim();
    }

    public async Task<bool> DarDeBajaAsync(int id, CancellationToken ct)
    {
        // El afiliado sale de la agenda y conserva su historial.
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
