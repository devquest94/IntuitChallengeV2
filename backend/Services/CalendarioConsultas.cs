namespace ConsultasPlan.Services;

public sealed class CalendarioConsultas(TimeProvider reloj)
{
    private static readonly TimeZoneInfo Zona =
        TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");

    public DateTime AhoraUtc => reloj.GetUtcNow().UtcDateTime;

    public DateTime AhoraLocal => EnBuenosAires(AhoraUtc);

    public static DateTime HoraLocalAUtc(DateTime fechaLocal) =>
        TimeZoneInfo.ConvertTimeToUtc(fechaLocal, Zona);

    public static DateTime EnBuenosAires(DateTime fecha)
    {
        // El formulario y las bases existentes guardan hora local sin offset.
        return fecha.Kind == DateTimeKind.Unspecified
            ? fecha
            : TimeZoneInfo.ConvertTimeFromUtc(fecha.ToUniversalTime(), Zona);
    }
}
