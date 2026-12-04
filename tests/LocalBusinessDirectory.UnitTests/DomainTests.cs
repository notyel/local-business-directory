using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Operations;

namespace LocalBusinessDirectory.UnitTests;

[TestClass]
public sealed class TextUtilsTests
{
    [TestMethod]
    [DataRow("Panadería La Espiga", "panaderia-la-espiga")]
    [DataRow("  Ñandú & Cía. S.A.S  ", "nandu-cia-s-a-s")]
    [DataRow("Bogotá, D.C.", "bogota-d-c")]
    [DataRow("!!!", "n-a")]
    public void Slugify_removes_accents_and_symbols(string input, string expected) =>
        Assert.AreEqual(expected, TextUtils.Slugify(input));

    [TestMethod]
    public void Slugify_truncates_without_trailing_dash() =>
        Assert.IsFalse(TextUtils.Slugify(new string('a', 79) + " bbb", 80).EndsWith('-'));

    [TestMethod]
    [DataRow("BOGOTÁ, D.C.", "Bogotá, D.C.")]
    [DataRow("CARTAGENA DE INDIAS", "Cartagena de Indias")]
    [DataRow("ARCHIPIÉLAGO DE SAN ANDRÉS, PROVIDENCIA Y SANTA CATALINA", "Archipiélago de San Andrés, Providencia y Santa Catalina")]
    public void Title_case_respects_spanish_connectors(string input, string expected) =>
        Assert.AreEqual(expected, TextUtils.ToSpanishTitleCase(input));

    [TestMethod]
    public void Normalize_for_comparison_collapses_spaces_and_case() =>
        Assert.AreEqual("cafe el molino", TextUtils.NormalizeForComparison("  Café   EL-Molino "));
}

[TestClass]
public sealed class ContactValidationTests
{
    [TestMethod]
    [DataRow("300 123 4567", "+573001234567")]
    [DataRow("+57 (605) 660-1234", "+576056601234")]
    [DataRow("573151234567", "+573151234567")]
    public void Valid_colombian_numbers_are_normalized_to_e164(string input, string expected)
    {
        Assert.IsTrue(ColombianPhone.TryNormalize(input, out var e164));
        Assert.AreEqual(expected, e164);
    }

    [TestMethod]
    [DataRow("12345")]
    [DataRow("2001234567")]
    [DataRow("6091234567")]
    [DataRow("")]
    [DataRow(null)]
    public void Invalid_numbers_are_rejected(string? input) => Assert.IsFalse(ColombianPhone.TryNormalize(input, out _));

    [TestMethod]
    public void Format_groups_digits() => Assert.AreEqual("+57 300 123 4567", ColombianPhone.Format("+573001234567"));

    [TestMethod]
    [DataRow("negocio.com.co", true)]
    [DataRow("https://www.negocio.co/ruta", true)]
    [DataRow("javascript:alert(1)", false)]
    [DataRow("ftp://archivos.co", false)]
    [DataRow("localhost", false)]
    public void Website_urls_must_be_http_or_https(string input, bool valid) =>
        Assert.AreEqual(valid, WebUrl.TryNormalize(input, out _));

    [TestMethod]
    [DataRow("https://www.instagram.com/negocio", true)]
    [DataRow("instagram.com/negocio", true)]
    [DataRow("https://instagram.com.evil.co/negocio", false)]
    [DataRow("https://facebook.com/negocio", false)]
    public void Social_urls_must_match_the_network_domain(string input, bool valid) =>
        Assert.AreEqual(valid, WebUrl.TryNormalizeForDomains(input, WebUrl.InstagramDomains, out _));
}

[TestClass]
public sealed class OpeningHoursTests
{
    private static readonly IReadOnlyCollection<HourExceptionRule> NoExceptions = [];

    [TestMethod]
    public void Open_during_interval_and_closed_outside()
    {
        HourInterval[] weekly = [new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)), new(DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(18, 0))];
        var monday = new DateTime(2026, 11, 30);
        Assert.AreEqual(OpenState.Open, OpeningHours.GetState(weekly, NoExceptions, monday.AddHours(9)));
        Assert.AreEqual(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, monday.AddHours(13)));
        Assert.AreEqual(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, monday.AddHours(18)));
        Assert.AreEqual(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, monday.AddDays(1).AddHours(9)));
    }

    [TestMethod]
    public void Intervals_crossing_midnight_continue_the_next_day()
    {
        HourInterval[] weekly = [new(DayOfWeek.Friday, new TimeOnly(18, 0), new TimeOnly(2, 0))];
        var friday = new DateTime(2026, 11, 27);
        Assert.AreEqual(OpenState.Open, OpeningHours.GetState(weekly, NoExceptions, friday.AddHours(23)));
        Assert.AreEqual(OpenState.Open, OpeningHours.GetState(weekly, NoExceptions, friday.AddDays(1).AddHours(1)));
        Assert.AreEqual(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, friday.AddDays(1).AddHours(3)));
    }

    [TestMethod]
    public void Exceptions_override_weekly_schedule()
    {
        HourInterval[] weekly = [new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0))];
        var monday = new DateTime(2026, 11, 30);
        var closed = new[] { new HourExceptionRule(DateOnly.FromDateTime(monday), true, null, null) };
        Assert.AreEqual(OpenState.Closed, OpeningHours.GetState(weekly, closed, monday.AddHours(10)));
        var special = new[] { new HourExceptionRule(DateOnly.FromDateTime(monday), false, new TimeOnly(9, 0), new TimeOnly(11, 0)) };
        Assert.AreEqual(OpenState.Open, OpeningHours.GetState(weekly, special, monday.AddHours(10)));
        Assert.AreEqual(OpenState.Closed, OpeningHours.GetState(weekly, special, monday.AddHours(12)));
    }

    [TestMethod]
    public void Unknown_when_no_schedule() =>
        Assert.AreEqual(OpenState.Unknown, OpeningHours.GetState([], NoExceptions, new DateTime(2026, 11, 30)));

    [TestMethod]
    public void Validation_detects_overlaps_equal_times_and_too_many_intervals()
    {
        Assert.IsNotEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)), new(DayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(13, 0))]));
        Assert.IsNotEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(8, 0))]));
        Assert.IsNotEmpty(OpeningHours.Validate(Enumerable.Range(0, 4).Select(i => new HourInterval(DayOfWeek.Monday, new TimeOnly(i * 3, 0), new TimeOnly(i * 3 + 1, 0))).ToList()));
        Assert.IsNotEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(20, 0), new TimeOnly(2, 0)), new(DayOfWeek.Monday, new TimeOnly(22, 0), new TimeOnly(23, 0))]));
        Assert.IsEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)), new(DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(2, 0))]));
    }
}

[TestClass]
public sealed class ColombiaTimeTests
{
    private static DateTime Utc(int year, int month, int day, int hour) => new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Colombia_time_is_utc_minus_five() =>
        Assert.AreEqual(new DateTime(2026, 11, 27, 7, 0, 0), ColombiaTime.FromUtc(Utc(2026, 11, 27, 12)));

    [TestMethod]
    public void Iana_and_windows_ids_resolve_to_the_same_rules()
    {
        var iana = TimeZoneInfo.FindSystemTimeZoneById(ColombiaTime.IanaId);
        var windows = TimeZoneInfo.FindSystemTimeZoneById(ColombiaTime.WindowsId);
        Assert.AreEqual(iana.GetUtcOffset(Utc(2026, 7, 1, 0)), windows.GetUtcOffset(Utc(2026, 7, 1, 0)));
    }

    [TestMethod]
    public void Date_changes_at_colombian_midnight()
    {
        Assert.AreEqual(new DateOnly(2026, 12, 31), ColombiaTime.DateOf(Utc(2027, 1, 1, 4)));
        Assert.AreEqual(new DateOnly(2027, 1, 1), ColombiaTime.DateOf(Utc(2027, 1, 1, 5)));
    }

    [TestMethod]
    public void Start_of_day_is_a_utc_instant()
    {
        var start = ColombiaTime.StartOfDayUtc(new DateOnly(2026, 12, 3));
        Assert.AreEqual(Utc(2026, 12, 3, 5), start);
        Assert.AreEqual(DateTimeKind.Utc, start.Kind);
    }

    [TestMethod]
    public void Months_are_added_on_the_colombian_calendar()
    {
        // 31 de enero a las 8:00 p. m. en Colombia ya es 1 de febrero en UTC.
        var end = ColombiaTime.AddMonths(Utc(2027, 2, 1, 1), 1);
        Assert.AreEqual(new DateOnly(2027, 2, 28), ColombiaTime.DateOf(end));
        Assert.AreEqual(DateTimeKind.Utc, end.Kind);
    }

    [TestMethod]
    [DataRow(DateTimeKind.Unspecified)]
    [DataRow(DateTimeKind.Local)]
    public void Non_utc_instants_are_rejected(DateTimeKind kind)
    {
        var value = DateTime.SpecifyKind(Utc(2026, 12, 3, 12), kind);
        Assert.ThrowsExactly<ArgumentException>(() => ColombiaTime.FromUtc(value));
        Assert.ThrowsExactly<ArgumentException>(() => ColombiaTime.AddMonths(value, 1));
    }
}

[TestClass]
public sealed class GeoPointTests
{
    [TestMethod]
    public void Colombia_bounds_include_san_andres_and_leticia_but_not_quito()
    {
        Assert.IsTrue(GeoPoint.IsInColombia(12.5847, -81.7006));
        Assert.IsTrue(GeoPoint.IsInColombia(-4.2153, -69.9406));
        Assert.IsFalse(GeoPoint.IsInColombia(-0.1807, -78.4678 + 20));
        Assert.IsFalse(GeoPoint.IsInColombia(40.4, -3.7));
    }

    [TestMethod]
    public void Distance_between_cartagena_and_barranquilla_is_about_105_km()
    {
        var meters = GeoPoint.DistanceMeters(10.3910, -75.4794, 10.9685, -74.7813);
        Assert.IsInRange(95_000, 110_000, meters);
    }

    [TestMethod]
    public void Points_use_longitude_as_x_and_srid_4326()
    {
        var point = GeoPoint.Create(10.39, -75.47);
        Assert.AreEqual(-75.47, point.X);
        Assert.AreEqual(10.39, point.Y);
        Assert.AreEqual(4326, point.SRID);
    }
}

[TestClass]
public sealed class UserLockoutTests
{
    [TestMethod]
    public void Lockout_after_max_attempts_grows_exponentially_and_resets_on_success()
    {
        var user = new User();
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 4; i++)
        {
            Assert.IsFalse(user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24)));
        }

        Assert.IsTrue(user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24)));
        Assert.AreEqual(now.AddMinutes(15), user.LockoutEnd);
        Assert.IsTrue(user.IsLockedOut(now.AddMinutes(10)));
        Assert.IsFalse(user.IsLockedOut(now.AddMinutes(16)));

        for (var i = 0; i < 5; i++)
        {
            user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24));
        }

        Assert.AreEqual(now.AddMinutes(30), user.LockoutEnd);
        user.RegisterSuccessfulLogin(now);
        Assert.IsNull(user.LockoutEnd);
        Assert.AreEqual(0, user.FailedLoginCount);
    }

    [TestMethod]
    public void Lockout_is_capped_at_maximum()
    {
        var user = new User { LockoutCount = 20 };
        var now = DateTime.UtcNow;
        for (var i = 0; i < 5; i++)
        {
            user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24));
        }

        Assert.AreEqual(now.AddHours(24), user.LockoutEnd);
    }

    [TestMethod]
    public void Sessions_are_active_until_expired_or_revoked()
    {
        var now = DateTime.UtcNow;
        var session = new UserSession { ExpiresAt = now.AddHours(1) };
        Assert.IsTrue(session.IsActive(now));
        session.Revoke(now, "SignOut");
        Assert.IsFalse(session.IsActive(now));
        session.Revoke(now.AddMinutes(1), "Otra");
        Assert.AreEqual("SignOut", session.RevokedReason);
    }
}

[TestClass]
public sealed class EmailMessageTests
{
    [TestMethod]
    public void Failed_attempts_back_off_and_stop_after_five()
    {
        var now = DateTime.UtcNow;
        var message = new EmailMessage();
        message.MarkFailedAttempt(now, "smtp caído");
        Assert.AreEqual(EmailStatus.Pending, message.Status);
        Assert.AreEqual(now.AddMinutes(1), message.NextAttemptAt);
        message.MarkFailedAttempt(now, "smtp caído");
        Assert.AreEqual(now.AddMinutes(2), message.NextAttemptAt);
        for (var i = 0; i < 3; i++)
        {
            message.MarkFailedAttempt(now, new string('e', 3000));
        }

        Assert.AreEqual(EmailStatus.Failed, message.Status);
        Assert.AreEqual(2000, message.LastError!.Length);
    }
}

[TestClass]
public sealed class OpeningHoursNextChangeTests
{
    // 2026-11-25 es miércoles.
    private static readonly DateTime Wednesday = new(2026, 11, 25, 0, 0, 0);

    private static HourInterval Interval(DayOfWeek day, int opens, int closes) => new(day, new TimeOnly(opens, 0), new TimeOnly(closes, 0));

    [TestMethod]
    public void Open_reports_todays_closing_time()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 8, 18)], [], Wednesday.AddHours(10));
        Assert.AreEqual(new OpenChange(true, new TimeOnly(18, 0), 0), change);
    }

    [TestMethod]
    public void Closed_before_opening_reports_today()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 8, 18)], [], Wednesday.AddHours(6));
        Assert.AreEqual(new OpenChange(false, new TimeOnly(8, 0), 0), change);
    }

    [TestMethod]
    public void Closed_after_hours_skips_to_next_open_day()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 8, 18), Interval(DayOfWeek.Friday, 9, 12)], [], Wednesday.AddHours(20));
        Assert.AreEqual(new OpenChange(false, new TimeOnly(9, 0), 2), change);
    }

    [TestMethod]
    public void Interval_after_midnight_chains_the_closing_time()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 18, 0), Interval(DayOfWeek.Thursday, 0, 2)], [], Wednesday.AddHours(22));
        Assert.AreEqual(new OpenChange(true, new TimeOnly(2, 0), 1), change);
    }

    [TestMethod]
    public void Closed_exception_moves_opening_to_next_day()
    {
        var weekly = new[] { Interval(DayOfWeek.Wednesday, 8, 18), Interval(DayOfWeek.Thursday, 8, 18) };
        var change = OpeningHours.GetNextChange(weekly, [new HourExceptionRule(DateOnly.FromDateTime(Wednesday), true, null, null)], Wednesday.AddHours(6));
        Assert.AreEqual(new OpenChange(false, new TimeOnly(8, 0), 1), change);
    }

    [TestMethod]
    public void Without_hours_there_is_no_change() =>
        Assert.IsNull(OpeningHours.GetNextChange([], [], Wednesday));
}
