namespace LocalBusinessDirectory.Domain.Common;

/// <summary>
/// Única puerta entre UTC y la hora de Colombia. Los instantes se guardan y se comparan en UTC; solo se convierten
/// en los bordes (mostrar, interpretar lo que escribió el usuario y reglas de calendario).
/// </summary>
public static class ColombiaTime
{
    /// <summary>Identificador IANA de la zona (Linux, contenedores y PostgreSQL).</summary>
    public const string IanaId = "America/Bogota";

    /// <summary>Identificador de Windows de la misma zona.</summary>
    public const string WindowsId = "SA Pacific Standard Time";

    /// <summary>Zona horaria de Colombia. .NET resuelve los dos identificadores en cualquier plataforma con ICU.</summary>
    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.TryFindSystemTimeZoneById(IanaId, out var zone)
        ? zone
        : TimeZoneInfo.FindSystemTimeZoneById(WindowsId);

    /// <summary>Convierte un instante UTC a la hora de pared de Colombia.</summary>
    /// <param name="utc">Instante con <see cref="DateTimeKind.Utc"/>.</param>
    /// <returns>Hora local con <see cref="DateTimeKind.Unspecified"/>.</returns>
    /// <exception cref="ArgumentException">Si el valor no está marcado como UTC.</exception>
    public static DateTime FromUtc(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(RequireUtc(utc), Zone);

    /// <summary>Fecha de Colombia en la que ocurre un instante UTC.</summary>
    /// <param name="utc">Instante con <see cref="DateTimeKind.Utc"/>.</param>
    /// <returns>La fecha local.</returns>
    /// <exception cref="ArgumentException">Si el valor no está marcado como UTC.</exception>
    public static DateOnly DateOf(DateTime utc) => DateOnly.FromDateTime(FromUtc(utc));

    /// <summary>Instante UTC en el que empieza un día en Colombia.</summary>
    /// <param name="date">Fecha local.</param>
    /// <returns>El instante con <see cref="DateTimeKind.Utc"/>.</returns>
    public static DateTime StartOfDayUtc(DateOnly date) => ToUtc(date.ToDateTime(TimeOnly.MinValue));

    /// <summary>Suma meses sobre el calendario de Colombia: en UTC, la noche del último día cae ya en el mes siguiente.</summary>
    /// <param name="utc">Instante con <see cref="DateTimeKind.Utc"/>.</param>
    /// <param name="months">Meses por sumar.</param>
    /// <returns>El instante con <see cref="DateTimeKind.Utc"/>.</returns>
    /// <exception cref="ArgumentException">Si el valor no está marcado como UTC.</exception>
    public static DateTime AddMonths(DateTime utc, int months) => ToUtc(FromUtc(utc).AddMonths(months));

    private static DateTime ToUtc(DateTime local) => TimeZoneInfo.ConvertTimeToUtc(local, Zone);

    private static DateTime RequireUtc(DateTime value) => value.Kind == DateTimeKind.Utc
        ? value
        : throw new ArgumentException($"Se esperaba un instante UTC y llegó {value.Kind}.", nameof(value));
}
