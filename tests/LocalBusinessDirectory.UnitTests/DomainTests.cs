using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Operations;

namespace LocalBusinessDirectory.UnitTests;

public sealed class TextUtilsTests
{
    [Theory]
    [InlineData("Panadería La Espiga", "panaderia-la-espiga")]
    [InlineData("  Ñandú & Cía. S.A.S  ", "nandu-cia-s-a-s")]
    [InlineData("Bogotá, D.C.", "bogota-d-c")]
    [InlineData("!!!", "n-a")]
    public void Slugify_removes_accents_and_symbols(string input, string expected) =>
        Assert.Equal(expected, TextUtils.Slugify(input));

    [Fact]
    public void Slugify_truncates_without_trailing_dash() =>
        Assert.False(TextUtils.Slugify(new string('a', 79) + " bbb", 80).EndsWith('-'));

    [Theory]
    [InlineData("BOGOTÁ, D.C.", "Bogotá, D.C.")]
    [InlineData("CARTAGENA DE INDIAS", "Cartagena de Indias")]
    [InlineData("ARCHIPIÉLAGO DE SAN ANDRÉS, PROVIDENCIA Y SANTA CATALINA", "Archipiélago de San Andrés, Providencia y Santa Catalina")]
    public void Title_case_respects_spanish_connectors(string input, string expected) =>
        Assert.Equal(expected, TextUtils.ToSpanishTitleCase(input));

    [Fact]
    public void Normalize_for_comparison_collapses_spaces_and_case() =>
        Assert.Equal("cafe el molino", TextUtils.NormalizeForComparison("  Café   EL-Molino "));
}

public sealed class ContactValidationTests
{
    [Theory]
    [InlineData("300 123 4567", "+573001234567")]
    [InlineData("+57 (605) 660-1234", "+576056601234")]
    [InlineData("573151234567", "+573151234567")]
    public void Valid_colombian_numbers_are_normalized_to_e164(string input, string expected)
    {
        Assert.True(ColombianPhone.TryNormalize(input, out var e164));
        Assert.Equal(expected, e164);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("2001234567")]
    [InlineData("6091234567")]
    [InlineData("")]
    [InlineData(null)]
    public void Invalid_numbers_are_rejected(string? input) => Assert.False(ColombianPhone.TryNormalize(input, out _));

    [Fact]
    public void Format_groups_digits() => Assert.Equal("+57 300 123 4567", ColombianPhone.Format("+573001234567"));

    [Theory]
    [InlineData("negocio.com.co", true)]
    [InlineData("https://www.negocio.co/ruta", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("ftp://archivos.co", false)]
    [InlineData("localhost", false)]
    public void Website_urls_must_be_http_or_https(string input, bool valid) =>
        Assert.Equal(valid, WebUrl.TryNormalize(input, out _));

    [Theory]
    [InlineData("https://www.instagram.com/negocio", true)]
    [InlineData("instagram.com/negocio", true)]
    [InlineData("https://instagram.com.evil.co/negocio", false)]
    [InlineData("https://facebook.com/negocio", false)]
    public void Social_urls_must_match_the_network_domain(string input, bool valid) =>
        Assert.Equal(valid, WebUrl.TryNormalizeForDomains(input, WebUrl.InstagramDomains, out _));
}

public sealed class OpeningHoursTests
{
    private static readonly IReadOnlyCollection<HourExceptionRule> NoExceptions = [];

    [Fact]
    public void Open_during_interval_and_closed_outside()
    {
        HourInterval[] weekly = [new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)), new(DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(18, 0))];
        var monday = new DateTime(2026, 11, 30);
        Assert.Equal(OpenState.Open, OpeningHours.GetState(weekly, NoExceptions, monday.AddHours(9)));
        Assert.Equal(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, monday.AddHours(13)));
        Assert.Equal(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, monday.AddHours(18)));
        Assert.Equal(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, monday.AddDays(1).AddHours(9)));
    }

    [Fact]
    public void Intervals_crossing_midnight_continue_the_next_day()
    {
        HourInterval[] weekly = [new(DayOfWeek.Friday, new TimeOnly(18, 0), new TimeOnly(2, 0))];
        var friday = new DateTime(2026, 11, 27);
        Assert.Equal(OpenState.Open, OpeningHours.GetState(weekly, NoExceptions, friday.AddHours(23)));
        Assert.Equal(OpenState.Open, OpeningHours.GetState(weekly, NoExceptions, friday.AddDays(1).AddHours(1)));
        Assert.Equal(OpenState.Closed, OpeningHours.GetState(weekly, NoExceptions, friday.AddDays(1).AddHours(3)));
    }

    [Fact]
    public void Exceptions_override_weekly_schedule()
    {
        HourInterval[] weekly = [new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0))];
        var monday = new DateTime(2026, 11, 30);
        var closed = new[] { new HourExceptionRule(DateOnly.FromDateTime(monday), true, null, null) };
        Assert.Equal(OpenState.Closed, OpeningHours.GetState(weekly, closed, monday.AddHours(10)));
        var special = new[] { new HourExceptionRule(DateOnly.FromDateTime(monday), false, new TimeOnly(9, 0), new TimeOnly(11, 0)) };
        Assert.Equal(OpenState.Open, OpeningHours.GetState(weekly, special, monday.AddHours(10)));
        Assert.Equal(OpenState.Closed, OpeningHours.GetState(weekly, special, monday.AddHours(12)));
    }

    [Fact]
    public void Unknown_when_no_schedule() =>
        Assert.Equal(OpenState.Unknown, OpeningHours.GetState([], NoExceptions, DateTime.Now));

    [Fact]
    public void Validation_detects_overlaps_equal_times_and_too_many_intervals()
    {
        Assert.NotEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)), new(DayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(13, 0))]));
        Assert.NotEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(8, 0))]));
        Assert.NotEmpty(OpeningHours.Validate(Enumerable.Range(0, 4).Select(i => new HourInterval(DayOfWeek.Monday, new TimeOnly(i * 3, 0), new TimeOnly(i * 3 + 1, 0))).ToList()));
        Assert.NotEmpty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(20, 0), new TimeOnly(2, 0)), new(DayOfWeek.Monday, new TimeOnly(22, 0), new TimeOnly(23, 0))]));
        Assert.Empty(OpeningHours.Validate([new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)), new(DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(2, 0))]));
    }

    [Fact]
    public void Colombia_time_is_utc_minus_five() =>
        Assert.Equal(new DateTime(2026, 11, 27, 7, 0, 0), OpeningHours.ToColombiaTime(new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc)));
}

public sealed class GeoPointTests
{
    [Fact]
    public void Colombia_bounds_include_san_andres_and_leticia_but_not_quito()
    {
        Assert.True(GeoPoint.IsInColombia(12.5847, -81.7006));
        Assert.True(GeoPoint.IsInColombia(-4.2153, -69.9406));
        Assert.False(GeoPoint.IsInColombia(-0.1807, -78.4678 + 20));
        Assert.False(GeoPoint.IsInColombia(40.4, -3.7));
    }

    [Fact]
    public void Distance_between_cartagena_and_barranquilla_is_about_105_km()
    {
        var meters = GeoPoint.DistanceMeters(10.3910, -75.4794, 10.9685, -74.7813);
        Assert.InRange(meters, 95_000, 110_000);
    }

    [Fact]
    public void Points_use_longitude_as_x_and_srid_4326()
    {
        var point = GeoPoint.Create(10.39, -75.47);
        Assert.Equal(-75.47, point.X);
        Assert.Equal(10.39, point.Y);
        Assert.Equal(4326, point.SRID);
    }
}

public sealed class UserLockoutTests
{
    [Fact]
    public void Lockout_after_max_attempts_grows_exponentially_and_resets_on_success()
    {
        var user = new User();
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 4; i++)
        {
            Assert.False(user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24)));
        }

        Assert.True(user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24)));
        Assert.Equal(now.AddMinutes(15), user.LockoutEnd);
        Assert.True(user.IsLockedOut(now.AddMinutes(10)));
        Assert.False(user.IsLockedOut(now.AddMinutes(16)));

        for (var i = 0; i < 5; i++)
        {
            user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24));
        }

        Assert.Equal(now.AddMinutes(30), user.LockoutEnd);
        user.RegisterSuccessfulLogin(now);
        Assert.Null(user.LockoutEnd);
        Assert.Equal(0, user.FailedLoginCount);
    }

    [Fact]
    public void Lockout_is_capped_at_maximum()
    {
        var user = new User { LockoutCount = 20 };
        var now = DateTime.UtcNow;
        for (var i = 0; i < 5; i++)
        {
            user.RegisterFailedLogin(now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(24));
        }

        Assert.Equal(now.AddHours(24), user.LockoutEnd);
    }

    [Fact]
    public void Sessions_are_active_until_expired_or_revoked()
    {
        var now = DateTime.UtcNow;
        var session = new UserSession { ExpiresAt = now.AddHours(1) };
        Assert.True(session.IsActive(now));
        session.Revoke(now, "SignOut");
        Assert.False(session.IsActive(now));
        session.Revoke(now.AddMinutes(1), "Otra");
        Assert.Equal("SignOut", session.RevokedReason);
    }
}

public sealed class EmailMessageTests
{
    [Fact]
    public void Failed_attempts_back_off_and_stop_after_five()
    {
        var now = DateTime.UtcNow;
        var message = new EmailMessage();
        message.MarkFailedAttempt(now, "smtp caído");
        Assert.Equal(EmailStatus.Pending, message.Status);
        Assert.Equal(now.AddMinutes(1), message.NextAttemptAt);
        message.MarkFailedAttempt(now, "smtp caído");
        Assert.Equal(now.AddMinutes(2), message.NextAttemptAt);
        for (var i = 0; i < 3; i++)
        {
            message.MarkFailedAttempt(now, new string('e', 3000));
        }

        Assert.Equal(EmailStatus.Failed, message.Status);
        Assert.Equal(2000, message.LastError!.Length);
    }
}

public sealed class OpeningHoursNextChangeTests
{
    // 2026-11-25 es miércoles.
    private static readonly DateTime Wednesday = new(2026, 11, 25, 0, 0, 0);

    private static HourInterval Interval(DayOfWeek day, int opens, int closes) => new(day, new TimeOnly(opens, 0), new TimeOnly(closes, 0));

    [Fact]
    public void Open_reports_todays_closing_time()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 8, 18)], [], Wednesday.AddHours(10));
        Assert.Equal(new OpenChange(true, new TimeOnly(18, 0), 0), change);
    }

    [Fact]
    public void Closed_before_opening_reports_today()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 8, 18)], [], Wednesday.AddHours(6));
        Assert.Equal(new OpenChange(false, new TimeOnly(8, 0), 0), change);
    }

    [Fact]
    public void Closed_after_hours_skips_to_next_open_day()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 8, 18), Interval(DayOfWeek.Friday, 9, 12)], [], Wednesday.AddHours(20));
        Assert.Equal(new OpenChange(false, new TimeOnly(9, 0), 2), change);
    }

    [Fact]
    public void Interval_after_midnight_chains_the_closing_time()
    {
        var change = OpeningHours.GetNextChange([Interval(DayOfWeek.Wednesday, 18, 0), Interval(DayOfWeek.Thursday, 0, 2)], [], Wednesday.AddHours(22));
        Assert.Equal(new OpenChange(true, new TimeOnly(2, 0), 1), change);
    }

    [Fact]
    public void Closed_exception_moves_opening_to_next_day()
    {
        var weekly = new[] { Interval(DayOfWeek.Wednesday, 8, 18), Interval(DayOfWeek.Thursday, 8, 18) };
        var change = OpeningHours.GetNextChange(weekly, [new HourExceptionRule(DateOnly.FromDateTime(Wednesday), true, null, null)], Wednesday.AddHours(6));
        Assert.Equal(new OpenChange(false, new TimeOnly(8, 0), 1), change);
    }

    [Fact]
    public void Without_hours_there_is_no_change() =>
        Assert.Null(OpeningHours.GetNextChange([], [], Wednesday));
}
