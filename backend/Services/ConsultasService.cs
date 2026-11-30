using ConsultasPlan.Contratos;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public sealed class ConsultasService(
    AppDbContext db, CalendarioConsultas calendario, EscrituraSqlite escritura, CupoNutricion cupo)
{
    public async Task<IReadOnlyList<ConsultaDto>> ListarAsync(CancellationToken ct)
    {
        var ahora = calendario.AhoraLocal;
        var ordenadas = db.Consultas.AsNoTracking().OrderBy(c => c.FechaHora).ThenBy(c => c.Id);
        var consultas = await Proyectar(ordenadas).ToListAsync(ct);
        return consultas.Select(c => AgregarAcciones(c, ahora)).ToArray();
    }

    public async Task<ConsultaDto?> ObtenerAsync(int id, CancellationToken ct)
    {
        var consulta = await BuscarProyectada(id).SingleOrDefaultAsync(ct);
        return consulta is null ? null : AgregarAcciones(consulta, calendario.AhoraLocal);
    }

    internal Task<ResultadoConsulta<ConsultaDto>> CrearAsync(CrearConsultaRequest request, CancellationToken ct) =>
        escritura.EjecutarAsync(async () =>
        {
            var ahora = calendario.AhoraLocal;
            var fecha = CalendarioConsultas.EnBuenosAires(request.FechaHora!.Value);
            var modalidad = request.Modalidad!.Value;
            if (fecha <= ahora || fecha.Year == DateTime.MaxValue.Year)
                return Rechazo(TipoFallaConsulta.DatosInvalidos, "FECHA_INVALIDA", "Ingresá una fecha y hora futuras válidas.");

            var afiliado = await db.Afiliados.AsNoTracking().SingleOrDefaultAsync(a => a.Id == request.AfiliadoId, ct);
            if (afiliado is null)
                return Rechazo(TipoFallaConsulta.NoEncontrado, "AFILIADO_NO_ENCONTRADO", "Afiliado no encontrado.");
            if (!afiliado.IsActive)
                return Rechazo(TipoFallaConsulta.Conflicto, "AFILIADO_INACTIVO", "El afiliado está dado de baja.");
            if (afiliado.Bloqueado)
                return Rechazo(TipoFallaConsulta.Conflicto, "AFILIADO_BLOQUEADO", "El afiliado está bloqueado para agendar consultas.");

            var profesional = await db.Profesionales.AsNoTracking()
                .SingleOrDefaultAsync(p => p.Id == request.ProfesionalId, ct);
            if (profesional is null)
                return Rechazo(TipoFallaConsulta.NoEncontrado, "PROFESIONAL_NO_ENCONTRADO", "Profesional no encontrado.");

            if (CupoNutricion.Aplica(profesional.Especialidad, modalidad) &&
                await cupo.ValidarReservaAsync(afiliado.Id, fecha, ct) is { } fallaDeCupo)
            {
                return ResultadoConsulta<ConsultaDto>.Rechazo(fallaDeCupo);
            }

            var horarioOcupado = await db.Consultas.AnyAsync(c =>
                c.ProfesionalId == profesional.Id && c.FechaHora == fecha && c.Estado != EstadoConsulta.Cancelado, ct);
            if (horarioOcupado)
                return Rechazo(TipoFallaConsulta.Conflicto, "HORARIO_OCUPADO", "El profesional ya tiene una consulta en ese horario.");

            var consulta = new Consulta
            {
                AfiliadoId = afiliado.Id,
                ProfesionalId = profesional.Id,
                FechaHora = fecha,
                Estado = EstadoConsulta.Pendiente,
                Modalidad = modalidad,
                FechaCreacion = calendario.AhoraUtc,
                Motivo = request.Motivo.Trim()
            };
            db.Consultas.Add(consulta);
            await db.SaveChangesAsync(ct);
            return await ResultadoExitosoAsync(consulta.Id, ahora, ct);
        }, ct);

    internal Task<ResultadoConsulta<ConsultaDto>> CambiarEstadoAsync(int id, EstadoConsulta destino, CancellationToken ct) =>
        escritura.EjecutarAsync(async () =>
        {
            var consulta = await db.Consultas.FindAsync([id], ct);
            if (consulta is null)
                return Rechazo(TipoFallaConsulta.NoEncontrado, "CONSULTA_NO_ENCONTRADA", "Consulta no encontrada.");

            var ahora = calendario.AhoraLocal;
            var falla = CicloConsulta.Validar(consulta.Estado, destino, consulta.FechaHora, ahora);
            if (falla is not null)
                return ResultadoConsulta<ConsultaDto>.Rechazo(falla);

            if (consulta.Estado != destino)
            {
                consulta.Estado = destino;
                await db.SaveChangesAsync(ct);
            }

            return await ResultadoExitosoAsync(id, ahora, ct);
        }, ct);

    private IQueryable<ConsultaDto> BuscarProyectada(int id) =>
        Proyectar(db.Consultas.AsNoTracking().Where(c => c.Id == id));

    private static IQueryable<ConsultaDto> Proyectar(IQueryable<Consulta> origen) =>
        origen.Select(c => new ConsultaDto(
            c.Id,
            c.AfiliadoId,
            c.Afiliado == null ? null : new AfiliadoEnConsulta(c.Afiliado.Id, c.Afiliado.NombreCompleto, c.Afiliado.DNI),
            c.ProfesionalId,
            c.Profesional == null ? null : new ProfesionalEnConsulta(c.Profesional.Id, c.Profesional.NombreCompleto, c.Profesional.Especialidad),
            c.FechaHora, c.Estado, c.Modalidad, c.FechaCreacion, c.Motivo));

    private async Task<ResultadoConsulta<ConsultaDto>> ResultadoExitosoAsync(int id, DateTime ahora, CancellationToken ct)
    {
        var consulta = await BuscarProyectada(id).SingleAsync(ct);
        return ResultadoConsulta<ConsultaDto>.Exito(AgregarAcciones(consulta, ahora));
    }

    private static ConsultaDto AgregarAcciones(ConsultaDto consulta, DateTime ahora) =>
        consulta with { AccionesPermitidas = CicloConsulta.AccionesPermitidas(consulta.Estado, consulta.FechaHora, ahora) };

    private static ResultadoConsulta<ConsultaDto> Rechazo(TipoFallaConsulta tipo, string codigo, string mensaje) =>
        ResultadoConsulta<ConsultaDto>.Rechazo(new(tipo, codigo, mensaje));
}
