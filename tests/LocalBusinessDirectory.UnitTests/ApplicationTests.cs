using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Implementations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.UnitTests;

[TestClass]
public sealed class PasswordTests
{
    private readonly PasswordService _service = new(Options.Create(new SecurityOptions { PasswordHashIterations = 210_000 }));

    [TestMethod]
    public void Hash_is_salted_pbkdf2_and_verifies()
    {
        var user = new User();
        var first = _service.Hash(user, "Frase-Secreta-2026");
        var second = _service.Hash(user, "Frase-Secreta-2026");
        Assert.AreNotEqual(first, second);
        Assert.AreEqual(1, Convert.FromBase64String(first)[0]);
        Assert.AreEqual(PasswordCheck.Success, _service.Verify(user, first, "Frase-Secreta-2026"));
        Assert.AreEqual(PasswordCheck.Failed, _service.Verify(user, first, "frase-secreta-2026"));
    }

    [TestMethod]
    public void Lower_iteration_hashes_request_rehash()
    {
        var weak = new PasswordService(Options.Create(new SecurityOptions { PasswordHashIterations = 10_000 }));
        var user = new User();
        var hash = weak.Hash(user, "Frase-Secreta-2026");
        Assert.AreEqual(PasswordCheck.SuccessRehashNeeded, _service.Verify(user, hash, "Frase-Secreta-2026"));
    }

    [TestMethod]
    [DataRow("corta", false)]
    [DataRow("1234567890", false)]
    [DataRow("aaaaaaaaaaaa", false)]
    [DataRow("ana@correo.co", false)]
    [DataRow("Una frase larga y segura", true)]
    public void Policy_rules(string password, bool valid) =>
        Assert.AreEqual(valid, PasswordPolicy.Validate(password, "ana@correo.co").Count == 0);

    [TestMethod]
    public void Policy_rejects_too_long_passwords() =>
        Assert.IsNotEmpty(PasswordPolicy.Validate(new string('x', 120) + "abcdefghij", null));
}

[TestClass]
public sealed class SecureTokenTests
{
    [TestMethod]
    public void Tokens_are_random_url_safe_and_hashed()
    {
        var a = SecureTokens.Generate();
        var b = SecureTokens.Generate();
        Assert.AreNotEqual(a, b);
        Assert.AreEqual(43, a.Length);
        Assert.DoesNotContain("+", a);
        Assert.DoesNotContain("/", a);
        Assert.AreEqual(64, SecureTokens.Hash(a).Length);
        Assert.AreEqual(SecureTokens.Hash(a), SecureTokens.Hash(a));
        Assert.AreNotEqual(SecureTokens.Hash(a), SecureTokens.Hash(b));
    }
}

[TestClass]
public sealed class SessionCacheTests
{
    [TestMethod]
    public void Invalidating_a_user_discards_cached_sessions()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new SessionCache(memory, Options.Create(new SecurityOptions()));
        var principal = new SessionPrincipal(Guid.NewGuid(), Guid.NewGuid(), "Ana", "a@b.co", true, [], "stamp");
        cache.Set(principal);
        Assert.IsTrue(cache.TryGet(principal.SessionId, out var cached));
        Assert.AreEqual(principal, cached);
        cache.InvalidateUser(principal.UserId);
        Assert.IsFalse(cache.TryGet(principal.SessionId, out _));
    }
}

[TestClass]
public sealed class ImageSignatureTests
{
    [TestMethod]
    public void Detects_jpeg_png_and_webp_and_rejects_others()
    {
        Assert.AreEqual("image/jpeg", ImageSignature.Detect([0xFF, 0xD8, 0xFF, 0xE0])?.ContentType);
        Assert.AreEqual("image/png", ImageSignature.Detect([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00])?.ContentType);
        Assert.AreEqual("image/webp", ImageSignature.Detect("RIFF\0\0\0\0WEBPVP8 "u8)?.ContentType);
        Assert.IsNull(ImageSignature.Detect("<svg xmlns="u8));
        Assert.IsNull(ImageSignature.Detect("GIF89a"u8));
        Assert.IsNull(ImageSignature.Detect([]));
    }
}

[TestClass]
public sealed class EmailTemplateTests
{
    private static readonly TemplateRenderer Renderer = new(new MailFactory(), Options.Create(new MailingSettings { SiteUrl = "https://nayuba.test/" }), TimeProvider.System);

    [TestMethod]
    public void Templates_encode_user_content_and_include_text_version()
    {
        var content = Renderer.Render(EmailTemplates.VerifyEmail("<img src=x onerror=alert(1)>", "https://directorio.co/cuenta/verificar-correo?token=abc&x=1"));
        Assert.DoesNotContain("<img src=x", content.HtmlBody); // las únicas <img> son los logotipos de la plantilla
        Assert.Contains("&lt;img src=x", content.HtmlBody);
        Assert.Contains("https://directorio.co/cuenta/verificar-correo?token=abc&amp;x=1", content.HtmlBody);
        Assert.Contains("https://directorio.co/cuenta/verificar-correo?token=abc&x=1", content.TextBody);
        Assert.Contains("Confirmar mi correo: https://directorio.co/cuenta/verificar-correo?token=abc&x=1", content.TextBody);
        Assert.Contains("Hola <img src=x onerror=alert(1)>,", content.TextBody); // texto plano: no se interpreta
    }

    [TestMethod]
    public void Every_mail_type_renders_with_nayuba_branding_and_no_leftover_placeholders()
    {
        Assert.AreEqual(Enum.GetValues<MailType>().Length, MailFactory.RegisteredTypes.Count);
        var requests = new[]
        {
            EmailTemplates.VerifyEmail("Ana", "https://nayuba.test/v"),
            EmailTemplates.PasswordReset("Ana", "https://nayuba.test/r"),
            EmailTemplates.PasswordChanged("Ana"),
            EmailTemplates.NewReview("Ana", "Café Río", 4, "https://nayuba.test/n", photoCount: 2),
            EmailTemplates.BusinessApproved("Ana", "Café Río", "https://nayuba.test/n"),
            EmailTemplates.BusinessSuspended("Ana", "Café Río", "Datos falsos"),
            EmailTemplates.ClaimResolved("Ana", "Café Río", true, null, "https://nayuba.test/m"),
            EmailTemplates.ClaimResolved("Ana", "Café Río", false, "Falta evidencia", "https://nayuba.test/n"),
            EmailTemplates.OwnershipTransferred("Ana", "Café Río"),
            EmailTemplates.OrderCreated("Ana", "ORD-1", "Plan Profesional", 149_700, "Transferencia", "https://nayuba.test/p"),
            EmailTemplates.OrderPaid("Ana", "ORD-1", "Plan Profesional", "https://nayuba.test/p"),
            EmailTemplates.SubscriptionExpiring("Ana", "Café Río", "Profesional", new DateTime(2026, 12, 24), "https://nayuba.test/m")
        };
        Assert.AreEqual(MailFactory.RegisteredTypes.Count, requests.Select(r => r.Type).Distinct().Count());

        foreach (var request in requests)
        {
            var mail = Renderer.Render(request);
            Assert.DoesNotContain("{{", mail.HtmlBody);
            Assert.DoesNotContain("{{", mail.Subject);
            Assert.DoesNotContain("{{", mail.TextBody);
            Assert.Contains("Nayuba", mail.HtmlBody);
            Assert.Contains("#17191D", mail.HtmlBody); // carbón de la marca
            Assert.DoesNotContain("Nakanaba</p>", mail.HtmlBody);
            Assert.Contains("https://nayuba.test/privacidad", mail.HtmlBody);
            Assert.StartsWith("Hola Ana,", mail.TextBody[mail.TextBody.IndexOf("Hola", StringComparison.Ordinal)..]);
        }
    }

    [TestMethod]
    public void Subjects_include_dynamic_values_and_optional_sections_hide_when_empty()
    {
        var review = Renderer.Render(EmailTemplates.NewReview("Ana", "Café Río", 5, "https://nayuba.test/n"));
        Assert.AreEqual("Nueva reseña de 5 estrellas para Café Río", review.Subject);
        Assert.DoesNotContain("foto(s)", review.HtmlBody);
        Assert.Contains("★★★★★", review.HtmlBody);

        var withPhotos = Renderer.Render(EmailTemplates.NewReview("Ana", "Café Río", 3, "https://nayuba.test/n", photoCount: 2));
        Assert.Contains("con 2 foto(s)", withPhotos.HtmlBody);
        Assert.Contains("★★★☆☆", withPhotos.HtmlBody);

        var approved = Renderer.Render(EmailTemplates.ClaimResolved("Ana", "Café Río", true, null, "https://nayuba.test/m"));
        Assert.DoesNotContain("Nota del equipo", approved.HtmlBody);
        var rejected = Renderer.Render(EmailTemplates.ClaimResolved("Ana", "Café Río", false, "Falta el RUT", "https://nayuba.test/n"));
        Assert.Contains("Motivo:</strong> Falta el RUT", rejected.HtmlBody);
        Assert.StartsWith("No pudimos aprobar", rejected.Subject);
    }

    [TestMethod]
    public void Smtp_message_uses_from_address_and_authenticated_sender_like_nakanaba()
    {
        var settings = new SmtpSettings { User = "contacto@ejemplo.test", FromEmail = "no-reply@ejemplo.test", FromName = "Nayuba" };
        var message = SmtpEmailSender.BuildMessage(settings, new OutgoingEmail(["ana@correo.co"], "Asunto", "<p>Hola</p>", "Hola", "abc@ejemplo.test"));
        Assert.AreEqual("no-reply@ejemplo.test", ((MimeKit.MailboxAddress)message.From[0]).Address);
        Assert.AreEqual("contacto@ejemplo.test", message.Sender!.Address);
        Assert.AreEqual("abc@ejemplo.test", message.MessageId);
        Assert.AreEqual("ana@correo.co", ((MimeKit.MailboxAddress)message.To[0]).Address);
    }

    [TestMethod]
    public void Brand_images_travel_inside_the_message()
    {
        var rendered = Renderer.Render(EmailTemplates.VerifyEmail("Ana", "https://nayuba.test/verificar?token=abc"));
        Assert.Contains("cid:nayuba-icono.png", rendered.HtmlBody);
        Assert.Contains("cid:nakanaba-logo-white.png", rendered.HtmlBody);
        Assert.Contains("Hecho por", rendered.HtmlBody);

        var message = SmtpEmailSender.BuildMessage(new SmtpSettings { FromEmail = "no-reply@ejemplo.test" },
            new OutgoingEmail(["ana@correo.co"], rendered.Subject, rendered.HtmlBody, rendered.TextBody));
        var images = message.BodyParts.OfType<MimeKit.MimePart>().Where(p => p.ContentType.MediaType == "image").ToList();
        CollectionAssert.AreEqual(new[] { "nakanaba-logo-white.png", "nayuba-icono.png" }, images.Select(i => i.ContentId).Order().ToArray());
        foreach (var i in images)
        {
            Assert.AreEqual("png", i.ContentType.MediaSubtype);
        }
    }

    [TestMethod]
    public void Cop_amounts_use_colombian_format() =>
        Assert.AreEqual("$ 149.700 COP", EmailTemplates.FormatCop(149_700));

    [TestMethod]
    [DataRow("ana@correo.co", true)]
    [DataRow("ana@localhost", false)]
    [DataRow("no es correo", false)]
    [DataRow("", false)]
    public void Address_validation(string address, bool valid) => Assert.AreEqual(valid, EmailQueue.IsValidAddress(address));
}

[TestClass]
public sealed class SearchRulesTests
{
    [TestMethod]
    [DataRow(null, 5d)]
    [DataRow(0d, 5d)]
    [DataRow(3d, 2d)]
    [DataRow(7d, 5d)]
    [DataRow(30d, 25d)]
    [DataRow(500d, 50d)]
    public void Radius_is_normalized_to_allowed_values(double? requested, double expected) =>
        Assert.AreEqual(expected, DirectoryService.NormalizeRadius(requested));

    [TestMethod]
    public void Paging_is_normalized()
    {
        Assert.AreEqual((1, 20), Paging.Normalize(0, 0));
        Assert.AreEqual((3, 50), Paging.Normalize(3, 1000));
        Assert.AreEqual((10_000, 10), Paging.Normalize(int.MaxValue, 10));
    }

    [TestMethod]
    public void Paged_result_computes_pages()
    {
        var page = new PagedResult<int>([1, 2], 2, 2, 5);
        Assert.AreEqual(3, page.TotalPages);
        Assert.IsTrue(page.HasNext);
        Assert.IsTrue(page.HasPrevious);
    }
}
