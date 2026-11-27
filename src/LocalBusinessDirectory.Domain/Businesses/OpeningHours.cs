namespace LocalBusinessDirectory.Domain.Businesses;

public readonly record struct HourInterval(DayOfWeek Day, TimeOnly OpensAt, TimeOnly ClosesAt)
{
    /// <summary>Un intervalo cruza la medianoche si cierra antes o a la misma hora que abre (00:00 = medianoche).</summary>
    public bool CrossesMidnight => ClosesAt <= OpensAt;
}

public readonly record struct HourExceptionRule(DateOnly Date, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt);

public enum OpenState
{
    Unknown = 0,
    Open = 1,
    Closed = 2
}

/// <summary>Cálculo de horarios de atención en hora local de Colombia.</summary>
public static class OpeningHours
{
    public const int MaxIntervalsPerDay = 3;

    public static readonly TimeZoneInfo ColombiaTimeZone = ResolveColombiaTimeZone();

    public static DateTime ToColombiaTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), ColombiaTimeZone);

    /// <summary>
    /// Determina si el negocio está abierto. Si existe una excepción para la fecha, solo cuenta la excepción.
    /// Si no, cuentan los intervalos del día y los del día anterior que cruzan la medianoche.
    /// Sin horarios registrados el estado es desconocido.
    /// </summary>
    public static OpenState GetState(IReadOnlyCollection<HourInterval> weekly, IReadOnlyCollection<HourExceptionRule> exceptions, DateTime localNow)
    {
        var date = DateOnly.FromDateTime(localNow);
        var time = TimeOnly.FromDateTime(localNow);

        var exception = exceptions.Where(e => e.Date == date).Cast<HourExceptionRule?>().FirstOrDefault();
        if (exception is { } ex)
        {
            if (ex.IsClosed || ex.OpensAt is null || ex.ClosesAt is null)
            {
                return OpenState.Closed;
            }

            return IsWithinSameDayPart(ex.OpensAt.Value, ex.ClosesAt.Value, time) ? OpenState.Open : OpenState.Closed;
        }

        if (weekly.Count == 0)
        {
            return OpenState.Unknown;
        }

        var today = localNow.DayOfWeek;
        var yesterday = (DayOfWeek)(((int)today + 6) % 7);

        var open = weekly.Any(h =>
            (h.Day == today && IsWithinSameDayPart(h.OpensAt, h.ClosesAt, time)) ||
            (h.Day == yesterday && h.CrossesMidnight && time < h.ClosesAt));

        return open ? OpenState.Open : OpenState.Closed;
    }

    private static bool IsWithinSameDayPart(TimeOnly opens, TimeOnly closes, TimeOnly time) =>
        closes > opens ? time >= opens && time < closes : time >= opens;

    /// <summary>Valida los intervalos semanales. Devuelve mensajes de error en español.</summary>
    public static IReadOnlyList<string> Validate(IReadOnlyCollection<HourInterval> intervals)
    {
        var errors = new List<string>();
        foreach (var group in intervals.GroupBy(i => i.Day))
        {
            var dayName = DayName(group.Key);
            var list = group.OrderBy(i => i.OpensAt).ToList();
            if (list.Count > MaxIntervalsPerDay)
            {
                errors.Add($"{dayName}: máximo {MaxIntervalsPerDay} intervalos por día.");
            }

            if (list.Any(i => i.OpensAt == i.ClosesAt))
            {
                errors.Add($"{dayName}: la hora de cierre debe ser distinta de la de apertura.");
            }

            if (list.Count(i => i.CrossesMidnight) > 1 || list.Any(i => i.CrossesMidnight && i != list[^1]))
            {
                errors.Add($"{dayName}: solo el último intervalo del día puede terminar después de medianoche.");
            }

            for (var i = 1; i < list.Count; i++)
            {
                var previous = list[i - 1];
                if (previous.CrossesMidnight || list[i].OpensAt < previous.ClosesAt)
                {
                    errors.Add($"{dayName}: los intervalos no pueden solaparse.");
                    break;
                }
            }
        }

        return errors.Distinct().ToList();
    }

    public static string DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Lunes",
        DayOfWeek.Tuesday => "Martes",
        DayOfWeek.Wednesday => "Miércoles",
        DayOfWeek.Thursday => "Jueves",
        DayOfWeek.Friday => "Viernes",
        DayOfWeek.Saturday => "Sábado",
        _ => "Domingo"
    };

    /// <summary>Días ordenados de lunes a domingo.</summary>
    public static readonly DayOfWeek[] WeekOrder =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    private static TimeZoneInfo ResolveColombiaTimeZone()
    {
        foreach (var id in new[] { "America/Bogota", "SA Pacific Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz))
            {
                return tz;
            }
        }

        // Colombia no tiene horario de verano: UTC-5 fijo.
        return TimeZoneInfo.CreateCustomTimeZone("America/Bogota", TimeSpan.FromHours(-5), "Colombia", "COT");
    }
}
