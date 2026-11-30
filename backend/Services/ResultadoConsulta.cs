namespace ConsultasPlan.Services;

internal enum TipoFallaConsulta
{
    DatosInvalidos,
    NoEncontrado,
    Conflicto
}

internal sealed record FallaConsulta(
    TipoFallaConsulta Tipo,
    string Codigo,
    string Mensaje,
    string? Periodo = null);

internal sealed record ResultadoConsulta<T>(T? Datos, FallaConsulta? Falla) where T : class
{
    public static ResultadoConsulta<T> Exito(T datos) => new(datos, null);

    public static ResultadoConsulta<T> Rechazo(FallaConsulta falla) => new(null, falla);
}
