namespace ConsultasPlan.Services;

internal enum TipoFalla
{
    DatosInvalidos,
    NoEncontrado,
    Conflicto
}

internal sealed record Falla(
    TipoFalla Tipo,
    string Codigo,
    string Mensaje,
    string? Periodo = null);

internal sealed record Resultado<T>(T? Datos, Falla? Falla) where T : class
{
    public static Resultado<T> Exito(T datos) => new(datos, null);

    public static Resultado<T> Rechazo(Falla falla) => new(null, falla);
}
