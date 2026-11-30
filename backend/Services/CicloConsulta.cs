using ConsultasPlan.Models;

namespace ConsultasPlan.Services;

internal static class CicloConsulta
{
    private static readonly EstadoConsulta[] Estados = Enum.GetValues<EstadoConsulta>();

    public static EstadoConsulta[] AccionesPermitidas(EstadoConsulta actual, DateTime turno, DateTime ahora) =>
        Estados.Where(destino => destino != actual && Validar(actual, destino, turno, ahora) is null).ToArray();

    public static FallaConsulta? Validar(EstadoConsulta actual, EstadoConsulta destino, DateTime turno, DateTime ahora)
    {
        if (actual == destino)
            return null;

        if (actual is not (EstadoConsulta.Pendiente or EstadoConsulta.Confirmado) ||
            destino == EstadoConsulta.Pendiente)
        {
            return Conflicto("TRANSICION_INVALIDA", $"La consulta no puede pasar de {actual} a {destino}.");
        }

        return destino switch
        {
            EstadoConsulta.Confirmado when turno <= ahora =>
                Conflicto("CONFIRMACION_FUERA_DE_HORARIO", "Solo podés confirmar consultas futuras."),
            EstadoConsulta.Cancelado when turno - ahora < TimeSpan.FromHours(24) =>
                Conflicto("CANCELACION_FUERA_DE_PLAZO", "Podés cancelar con al menos 24 horas de anticipación."),
            EstadoConsulta.Atendido or EstadoConsulta.Inasistencia when turno > ahora =>
                Conflicto("CONSULTA_FUTURA", "Podés registrar la atención o la inasistencia desde la hora del turno."),
            EstadoConsulta.Atendido when turno.Year != ahora.Year =>
                Conflicto("ATENCION_FUERA_DEL_ANIO", "Solo podés registrar atenciones de consultas del año en curso."),
            _ => null
        };
    }

    private static FallaConsulta Conflicto(string codigo, string mensaje) =>
        new(TipoFallaConsulta.Conflicto, codigo, mensaje);
}
