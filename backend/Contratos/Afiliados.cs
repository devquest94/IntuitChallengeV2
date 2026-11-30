using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Contratos;

public sealed record GuardarAfiliadoRequest(
    [Required(ErrorMessage = "Ingresá el nombre completo."), StringLength(120)] string NombreCompleto,
    [Required, RegularExpression("^[0-9]{7,8}$", ErrorMessage = "El DNI debe tener 7 u 8 dígitos.")] string DNI,
    [Required, EmailAddress(ErrorMessage = "Ingresá un correo electrónico válido."), StringLength(254)] string Email,
    [Required(ErrorMessage = "Ingresá el teléfono."), StringLength(40)] string Telefono);

public sealed record AfiliadoDto(
    int Id,
    string NombreCompleto,
    string DNI,
    string Email,
    string Telefono,
    string Plan,
    int ConsultasUsadas,
    bool Bloqueado,
    DateTime? FechaBloqueo,
    DateTime CreatedAt,
    bool IsActive);
