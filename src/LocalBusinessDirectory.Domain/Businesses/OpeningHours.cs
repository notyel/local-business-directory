using LocalBusinessDirectory.Domain.Resources;

namespace LocalBusinessDirectory.Domain.Businesses;

/// <summary>Intervalo de atención de un día.</summary>
/// <param name="Day">Día.</param>
/// <param name="OpensAt">Hora de apertura.</param>
/// <param name="ClosesAt">Hora de cierre.</param>
public readonly record struct HourInterval(DayOfWeek Day, TimeOnly OpensAt, TimeOnly ClosesAt)
{
    /// <summary>Un intervalo cruza la medianoche si cierra antes o a la misma hora que abre (00:00 = medianoche).</summary>
    public bool CrossesMidnight => ClosesAt <= OpensAt;
}

/// <summary>Regla de una excepción de horario.</summary>
/// <param name="Date">Fecha.</param>
/// <param name="IsClosed">Si está cerrado todo el día.</param>
/// <param name="OpensAt">Hora de apertura.</param>
/// <param name="ClosesAt">Hora de cierre.</param>
public readonly record struct HourExceptionRule(DateOnly Date, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt);

/// <summary>Próximo cambio de horario: si cierra (<see cref="Closes"/>) o abre, a qué hora y en cuántos días desde hoy.</summary>
/// <param name="Closes">Hora de cierre.</param>
/// <param name="Time">Hora.</param>
/// <param name="DaysAhead">Días que faltan para el cambio.</param>
public readonly record struct OpenChange(bool Closes, TimeOnly Time, int DaysAhead);

/// <summary>Si un negocio está abierto en este momento.</summary>
public enum OpenState
{
    /// <summary>Sin horario registrado.</summary>
    Unknown = 0,

    /// <summary>Abierto.</summary>
    Open = 1,

    /// <summary>Cerrado.</summary>
    Closed = 2
}

/// <summary>Cálculo de horarios de atención en hora local de Colombia.</summary>
public static class OpeningHours
{
    /// <summary>Máximo de intervalos por día.</summary>
    public const int MaxIntervalsPerDay = 3;

    /// <summary>Zona horaria de Colombia.</summary>
    public static readonly TimeZoneInfo ColombiaTimeZone = ResolveColombiaTimeZone();

    /// <summary>Convierte de UTC a hora de Colombia.</summary>
    /// <param name="utc">Fecha en UTC.</param>
    /// <returns>El valor calculado.</returns>
    public static DateTime ToColombiaTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), ColombiaTimeZone);

    /// <summary>
    /// Determina si el negocio está abierto. Si existe una excepción para la fecha, solo cuenta la excepción.
    /// Si no, cuentan los intervalos del día y los del día anterior que cruzan la medianoche.
    /// Sin horarios registrados el estado es desconocido.
    /// </summary>
    /// <param name="weekly">Horario semanal.</param>
    /// <param name="exceptions">Excepciones de horario.</param>
    /// <param name="localNow">Hora local de Colombia.</param>
    /// <returns>Los datos solicitados (<see cref="OpenState"/>).</returns>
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

    /// <summary>
    /// Próximo cambio de estado: la hora de cierre si está abierto, o la próxima apertura (hasta 7 días) si está cerrado.
    /// Cada fecha usa su excepción si existe y, si no, el horario semanal; los intervalos contiguos se encadenan.
    /// </summary>
    /// <param name="weekly">Horario semanal.</param>
    /// <param name="exceptions">Excepciones de horario.</param>
    /// <param name="localNow">Hora local de Colombia.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    public static OpenChange? GetNextChange(IReadOnlyCollection<HourInterval> weekly, IReadOnlyCollection<HourExceptionRule> exceptions, DateTime localNow)
    {
        var today = DateOnly.FromDateTime(localNow);
        var periods = new List<(DateTime Start, DateTime End)>();
        for (var offset = -1; offset <= 7; offset++)
        {
            var date = today.AddDays(offset);
            var exception = exceptions.Where(e => e.Date == date).Cast<HourExceptionRule?>().FirstOrDefault();
            IEnumerable<(TimeOnly Opens, TimeOnly Closes)> intervals = exception is { } ex
                ? ex.IsClosed || ex.OpensAt is null || ex.ClosesAt is null ? [] : [(ex.OpensAt.Value, ex.ClosesAt.Value)]
                : weekly.Where(h => h.Day == date.DayOfWeek).Select(h => (h.OpensAt, h.ClosesAt));
            foreach (var (opens, closes) in intervals)
            {
                var start = date.ToDateTime(opens);
                var end = closes > opens ? date.ToDateTime(closes) : date.AddDays(1).ToDateTime(closes);
                periods.Add((start, end));
            }
        }

        if (periods.Count == 0)
        {
            return null;
        }

        var current = periods.Where(p => p.Start <= localNow && p.End > localNow).Select(p => (DateTime?)p.End).Max();
        if (current is { } closing)
        {
            // Un intervalo que empieza justo cuando termina el actual alarga el cierre (p. ej., 18:00–00:00 y 00:00–02:00).
            while (periods.Where(p => p.Start <= closing && p.End > closing).Select(p => (DateTime?)p.End).Max() is { } next)
            {
                closing = next;
            }

            return new OpenChange(true, TimeOnly.FromDateTime(closing), DateOnly.FromDateTime(closing).DayNumber - today.DayNumber);
        }

        var opening = periods.Where(p => p.Start > localNow).Select(p => (DateTime?)p.Start).Min();
        return opening is { } o ? new OpenChange(false, TimeOnly.FromDateTime(o), DateOnly.FromDateTime(o).DayNumber - today.DayNumber) : null;
    }

    private static bool IsWithinSameDayPart(TimeOnly opens, TimeOnly closes, TimeOnly time) =>
        closes > opens ? time >= opens && time < closes : time >= opens;

    /// <summary>Valida los intervalos semanales. Devuelve mensajes de error en español.</summary>
    /// <param name="intervals">Intervalos.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static IReadOnlyList<string> Validate(IReadOnlyCollection<HourInterval> intervals)
    {
        var errors = new List<string>();
        foreach (var group in intervals.GroupBy(i => i.Day))
        {
            var dayName = DayName(group.Key);
            var list = group.OrderBy(i => i.OpensAt).ToList();
            if (list.Count > MaxIntervalsPerDay)
            {
                errors.Add(ErrorMessages.Format(ErrorMessages.MaximoIntervalosPorDia, dayName, MaxIntervalsPerDay));
            }

            if (list.Any(i => i.OpensAt == i.ClosesAt))
            {
                errors.Add(ErrorMessages.Format(ErrorMessages.LaHoraDeCierreDebeSerDistintaDe, dayName));
            }

            if (list.Count(i => i.CrossesMidnight) > 1 || list.Any(i => i.CrossesMidnight && i != list[^1]))
            {
                errors.Add(ErrorMessages.Format(ErrorMessages.SoloElUltimoIntervaloDelDiaPuedeTerminar, dayName));
            }

            for (var i = 1; i < list.Count; i++)
            {
                var previous = list[i - 1];
                if (previous.CrossesMidnight || list[i].OpensAt < previous.ClosesAt)
                {
                    errors.Add(ErrorMessages.Format(ErrorMessages.LosIntervalosNoPuedenSolaparse, dayName));
                    break;
                }
            }
        }

        return errors.Distinct().ToList();
    }

    /// <summary>Nombre del día en español.</summary>
    /// <param name="day">Día.</param>
    /// <returns>El texto resultante.</returns>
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
