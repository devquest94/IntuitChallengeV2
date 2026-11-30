using System.ComponentModel.DataAnnotations;
using ConsultasPlan.Models;

namespace ConsultasPlan.Contratos;

public sealed record CrearConsultaRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná un afiliado.")] int AfiliadoId,
    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná un profesional.")] int ProfesionalId,
    [Required(ErrorMessage = "Ingresá la fecha y la hora.")] DateTime? FechaHora,
    [Required, EnumDataType(typeof(ModalidadConsulta))] ModalidadConsulta? Modalidad,
    [Required(ErrorMessage = "Ingresá el motivo."), StringLength(500)] string Motivo);

public sealed record ActualizarEstadoRequest(
    [Required, EnumDataType(typeof(EstadoConsulta))] EstadoConsulta? Estado);

public sealed record AfiliadoEnConsulta(int Id, string NombreCompleto, string DNI);

public sealed record ProfesionalEnConsulta(int Id, string NombreCompleto, string Especialidad);

public sealed record ConsultaDto(
    int Id,
    int? AfiliadoId,
    AfiliadoEnConsulta? Afiliado,
    int ProfesionalId,
    ProfesionalEnConsulta? Profesional,
    DateTime FechaHora,
    EstadoConsulta Estado,
    ModalidadConsulta Modalidad,
    DateTime FechaCreacion,
    string Motivo)
{
    public EstadoConsulta[] AccionesPermitidas { get; init; } = [];
}
