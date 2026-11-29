using System.Net;
using System.Text.Json;
using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>US-016 a US-019 y US-024: reseñas, favoritos, reportes, moderación, reclamaciones y analítica.</summary>
[Collection(AppCollection.Name)]
public sealed class EngagementTests(TestApp app)
{
    private const string GoodComment = "Excelente atención, productos frescos y precios justos. Volveré.";

    private async Task<Result> ReviewAsync(Guid userId, Guid businessId, int rating, string comment = GoodComment)
    {
        await using var scope = app.Scope();
        return await scope.ServiceProvider.GetRequiredService<IReviewService>().SaveAsync(new Actor(userId, false), businessId, new ReviewInput { Rating = rating, Comment = comment });
    }

    private async Task<(decimal Average, int Count)> RatingAsync(Guid businessId) =>
        await app.WithDbAsync(async db =>
        {
            var b = await db.Businesses.AsNoTracking().SingleAsync(x => x.Id == businessId);
            return (b.RatingAverage, b.ReviewCount);
        });

    [Fact]
    public async Task Reviews_update_average_one_per_user_and_owner_cannot_review()
    {
        var ownerEmail = Samples.Email("rev-owner");
        var ownerId = await app.CreateUserAsync(ownerEmail);
        var business = await app.CreateBusinessAsync(ownerId);
        var alice = await app.CreateUserAsync(Samples.Email("alice"));
        var bob = await app.CreateUserAsync(Samples.Email("bob"));

        Assert.True((await ReviewAsync(alice, business.Id, 5)).Succeeded);
        Assert.True((await ReviewAsync(bob, business.Id, 2)).Succeeded);
        Assert.Equal((3.5m, 2), await RatingAsync(business.Id));
        Assert.True(await app.WithDbAsync(db => db.EmailMessages.AnyAsync(m => m.ToAddress == ownerEmail && m.Subject.StartsWith("Nueva reseña"))));

        // Segunda reseña del mismo usuario: se edita la existente.
        Assert.True((await ReviewAsync(alice, business.Id, 3, "Cambié de opinión tras una segunda visita al local.")).Succeeded);
        Assert.Equal((2.5m, 2), await RatingAsync(business.Id));
        var aliceReviews = await app.WithDbAsync(db => db.Reviews.Where(r => r.UserId == alice && r.BusinessId == business.Id).ToListAsync());
        Assert.Single(aliceReviews);
        Assert.NotNull(aliceReviews[0].EditedAt);

        var own = await ReviewAsync(ownerId, business.Id, 5);
        Assert.False(own.Succeeded);
        Assert.Contains("propio negocio", own.FirstError);

        var invalid = await ReviewAsync(bob, business.Id, 6, "corto");
        Assert.Equal(2, invalid.Errors.Count);

        // La base de datos impide duplicados aunque se salte el servicio.
        await Assert.ThrowsAsync<DbUpdateException>(() => app.WithDbAsync(async db =>
        {
            db.Reviews.Add(new Review { BusinessId = business.Id, UserId = bob, Rating = 4, Comment = GoodComment, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }));

        await using (var scope = app.Scope())
        {
            var reviewId = await app.WithDbAsync(db => db.Reviews.Where(r => r.UserId == bob && r.BusinessId == business.Id).Select(r => r.Id).SingleAsync());
            Assert.Equal(ResultStatus.NotFound, (await scope.ServiceProvider.GetRequiredService<IReviewService>().DeleteAsync(new Actor(alice, false), reviewId)).Status);
            Assert.True((await scope.ServiceProvider.GetRequiredService<IReviewService>().DeleteAsync(new Actor(bob, false), reviewId)).Succeeded);
        }

        Assert.Equal((3.0m, 1), await RatingAsync(business.Id));

        var html = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("Cambié de opinión", html);
        Assert.Contains("· editada", html);
    }

    [Fact]
    public async Task Unverified_users_cannot_review_and_review_form_posts_over_http()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("rev2-owner"));
        var business = await app.CreateBusinessAsync(ownerId);
        var unverified = await app.CreateUserAsync(Samples.Email("rev-unverified"), verified: false);
        var result = await ReviewAsync(unverified, business.Id, 4);
        Assert.Equal(ResultStatus.Forbidden, result.Status);

        var email = Samples.Email("rev-http");
        await app.CreateUserAsync(email);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, email);
        var response = await Html.PostFormAsync(client, $"/negocios/{business.Slug}", $"/negocios/{business.Id}/resena", new Dictionary<string, string>
        {
            ["slug"] = business.Slug,
            ["ReviewForm.Rating"] = "4",
            ["ReviewForm.Comment"] = GoodComment
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal((4.0m, 1), await RatingAsync(business.Id));
        var mine = await client.GetStringAsync("/perfil/resenas");
        Assert.Contains(GoodComment, mine);
    }

    [Fact]
    public async Task Favorites_toggle_with_fetch_are_idempotent_and_listed()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("fav-owner"));
        var business = await app.CreateBusinessAsync(ownerId);
        var hidden = await app.CreateBusinessAsync(ownerId, b => { b.Latitude = 10.38; b.Longitude = -75.47; });
        var email = Samples.Email("fav");
        await app.CreateUserAsync(email);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, email);

        var noToken = await client.PostAsync($"/favoritos/{business.Id}", new FormUrlEncodedContent(new Dictionary<string, string> { ["favorite"] = "true" }));
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);

        var token = await Html.GetTokenAsync(client, $"/negocios/{business.Slug}");
        async Task<JsonElement> ToggleAsync(Guid id, bool favorite)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/favoritos/{id}")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["favorite"] = favorite ? "true" : "false" })
            };
            request.Headers.Add("RequestVerificationToken", token);
            request.Headers.Add("X-Requested-With", "fetch");
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        }

        Assert.True((await ToggleAsync(business.Id, true)).GetProperty("isFavorite").GetBoolean());
        Assert.Equal(1, (await ToggleAsync(business.Id, true)).GetProperty("count").GetInt32());
        await ToggleAsync(hidden.Id, true);
        await app.WithDbAsync(async db =>
        {
            var entity = await db.Businesses.SingleAsync(b => b.Id == hidden.Id);
            entity.Status = BusinessStatus.Unpublished;
            await db.SaveChangesAsync();
        });

        var list = await client.GetStringAsync("/favoritos");
        Assert.Contains($"/negocios/{business.Slug}", list);
        Assert.DoesNotContain($"/negocios/{hidden.Slug}", list);

        var off = await ToggleAsync(business.Id, false);
        Assert.False(off.GetProperty("isFavorite").GetBoolean());
        Assert.Equal(0, off.GetProperty("count").GetInt32());

        var anonymous = app.CreateBrowser();
        using var anonRequest = new HttpRequestMessage(HttpMethod.Post, $"/favoritos/{business.Id}");
        anonRequest.Headers.Add("X-Requested-With", "fetch");
        anonRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>());
        Assert.Contains((await anonymous.SendAsync(anonRequest)).StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.BadRequest });
    }

    [Fact]
    public async Task Reports_moderation_and_audit()
    {
        var adminId = await app.EnsureAdminAsync();
        var ownerEmail = Samples.Email("mod-owner");
        var ownerId = await app.CreateUserAsync(ownerEmail);
        var business = await app.CreateBusinessAsync(ownerId);
        var reporter = await app.CreateUserAsync(Samples.Email("reporter"));
        var reviewer = await app.CreateUserAsync(Samples.Email("reviewer"));
        Assert.True((await ReviewAsync(reviewer, business.Id, 1, "Reseña ofensiva que debería ser moderada.")).Succeeded);
        var reviewId = await app.WithDbAsync(db => db.Reviews.Where(r => r.UserId == reviewer).Select(r => r.Id).SingleAsync());

        await using var scope = app.Scope();
        var reports = scope.ServiceProvider.GetRequiredService<IReportService>();
        var moderation = scope.ServiceProvider.GetRequiredService<IModerationService>();
        var admin = new Actor(adminId, true);

        Assert.True((await reports.ReportBusinessAsync(new Actor(reporter, false), business.Id, new ReportInput { Reason = ReportReason.FalseInformation })).Succeeded);
        Assert.False((await reports.ReportBusinessAsync(new Actor(reporter, false), business.Id, new ReportInput { Reason = ReportReason.Duplicate })).Succeeded);
        Assert.False((await reports.ReportBusinessAsync(new Actor(ownerId, false), business.Id, new ReportInput { Reason = ReportReason.Fraud })).Succeeded);
        Assert.False((await reports.ReportBusinessAsync(new Actor(reviewer, false), business.Id, new ReportInput { Reason = ReportReason.Offensive })).Succeeded); // motivo de reseña
        Assert.False((await reports.ReportBusinessAsync(new Actor(reviewer, false), business.Id, new ReportInput { Reason = ReportReason.Other })).Succeeded); // falta detalle
        Assert.True((await reports.ReportReviewAsync(new Actor(reporter, false), reviewId, new ReportInput { Reason = ReportReason.Offensive })).Succeeded);

        Assert.True((await moderation.SetReviewHiddenAsync(admin, reviewId, true, "Lenguaje ofensivo")).Succeeded);
        Assert.Equal((0m, 0), await RatingAsync(business.Id));
        Assert.DoesNotContain("Reseña ofensiva", await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));
        Assert.Equal(ReportStatus.Resolved, await app.WithDbAsync(db => db.Reports.Where(r => r.ReviewId == reviewId).Select(r => r.Status).SingleAsync()));

        Assert.True((await moderation.SuspendBusinessAsync(admin, business.Id, "Información falsa comprobada")).Succeeded);
        Assert.Equal(HttpStatusCode.NotFound, (await app.CreateBrowser().GetAsync($"/negocios/{business.Slug}")).StatusCode);
        await using (var search = app.Scope())
        {
            var result = await search.ServiceProvider.GetRequiredService<LocalBusinessDirectory.Application.Directory.IDirectoryService>()
                .SearchAsync(new LocalBusinessDirectory.Application.Directory.SearchCriteria { Query = business.Slug.Split('-')[^5] });
            Assert.DoesNotContain(result.Results.Items, i => i.Id == business.Id);
        }

        Assert.True(await app.WithDbAsync(db => db.EmailMessages.AnyAsync(m => m.ToAddress == ownerEmail && m.Subject.Contains("suspendido"))));
        Assert.True((await moderation.ApproveBusinessAsync(admin, business.Id)).Succeeded);
        Assert.Equal(HttpStatusCode.OK, (await app.CreateBrowser().GetAsync($"/negocios/{business.Slug}")).StatusCode);

        var actions = await app.WithDbAsync(db => db.AuditLogs.Where(a => a.UserId == adminId).Select(a => a.Action).ToListAsync());
        Assert.Contains("review.hide", actions);
        Assert.Contains("business.suspend", actions);
        Assert.Contains("business.approve", actions);

        var adminBrowser = app.CreateBrowser();
        await Html.LoginAsync(adminBrowser, TestApp.AdminEmail);
        var queue = await adminBrowser.GetStringAsync("/admin/reportes?estado=Resolved");
        Assert.Contains(business.Slug, queue);
    }

    [Fact]
    public async Task Approving_under_review_business_publishes_it_and_verification_badge()
    {
        var adminId = await app.EnsureAdminAsync();
        var ownerId = await app.CreateUserAsync(Samples.Email("approve"));
        var name = Samples.UniqueName("Gemelo");
        await app.CreateBusinessAsync(ownerId, b => { b.Name = name; b.Latitude = 10.3; b.Longitude = -75.45; });
        var duplicate = await app.CreateBusinessAsync(ownerId, b => { b.Name = name; b.Latitude = 10.3001; b.Longitude = -75.4501; });
        Assert.Equal(BusinessStatus.UnderReview, duplicate.Status);

        var admin = app.CreateBrowser();
        await Html.LoginAsync(admin, TestApp.AdminEmail);
        var list = await admin.GetStringAsync("/admin/negocios?estado=UnderReview");
        Assert.Contains(duplicate.Slug, list);
        Assert.Equal(HttpStatusCode.Redirect, (await Html.PostFormAsync(admin, "/admin/negocios", $"/admin/negocios/{duplicate.Id}/aprobar", new Dictionary<string, string>())).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Html.PostFormAsync(admin, "/admin/negocios", $"/admin/negocios/{duplicate.Id}/verificacion", new Dictionary<string, string> { ["verified"] = "true" })).StatusCode);

        var page = await app.CreateBrowser().GetStringAsync($"/negocios/{duplicate.Slug}");
        Assert.Contains("Verificado", page);
    }

    [Fact]
    public async Task Ownership_claim_approval_transfers_ownership()
    {
        var adminId = await app.EnsureAdminAsync();
        var originalEmail = Samples.Email("orig");
        var originalOwner = await app.CreateUserAsync(originalEmail);
        var business = await app.CreateBusinessAsync(originalOwner);
        var claimantEmail = Samples.Email("claimant");
        var claimant = await app.CreateUserAsync(claimantEmail);
        var competitor = await app.CreateUserAsync(Samples.Email("competitor"));

        var client = app.CreateBrowser();
        await Html.LoginAsync(client, claimantEmail);
        var response = await Html.PostFormAsync(client, $"/negocios/{business.Slug}/reclamar", $"/negocios/{business.Slug}/reclamar", new Dictionary<string, string>
        {
            ["Input.Position"] = "Propietaria",
            ["Input.ContactPhone"] = "3001234567",
            ["Input.Evidence"] = "NIT 900123456-7 y registro mercantil de la Cámara de Comercio de Cartagena."
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("en revisión", await client.GetStringAsync($"/negocios/{business.Slug}"));

        await using var scope = app.Scope();
        var claims = scope.ServiceProvider.GetRequiredService<IOwnershipClaimService>();
        var duplicate = await claims.SubmitAsync(new Actor(claimant, false), business.Id, new ClaimInput { Position = "Dueña", ContactPhone = "3001234567", Evidence = new string('x', 40) });
        Assert.False(duplicate.Succeeded);
        Assert.True((await claims.SubmitAsync(new Actor(competitor, false), business.Id, new ClaimInput { Position = "Gerente", ContactPhone = "3007654321", Evidence = new string('y', 40) })).Succeeded);
        Assert.False((await claims.SubmitAsync(new Actor(originalOwner, false), business.Id, new ClaimInput { Position = "Dueño", ContactPhone = "3001112222", Evidence = new string('z', 40) })).Succeeded);

        var claimId = await app.WithDbAsync(db => db.OwnershipClaims.Where(c => c.ClaimantId == claimant).Select(c => c.Id).SingleAsync());
        Assert.False((await claims.ResolveAsync(new Actor(adminId, true), claimId, false, null)).Succeeded); // rechazo sin motivo
        Assert.True((await claims.ResolveAsync(new Actor(adminId, true), claimId, true, "Documentos verificados")).Succeeded);

        Assert.Equal(claimant, await app.WithDbAsync(db => db.Businesses.Where(b => b.Id == business.Id).Select(b => b.OwnerId).SingleAsync()));
        Assert.Equal(ClaimStatus.Rejected, await app.WithDbAsync(db => db.OwnershipClaims.Where(c => c.ClaimantId == competitor).Select(c => c.Status).SingleAsync()));
        Assert.True(await app.WithDbAsync(db => db.EmailMessages.AnyAsync(m => m.ToAddress == originalEmail && m.Subject.StartsWith("Cambio de propietario"))));
        Assert.Contains($"/mis-negocios/{business.Id}", await client.GetStringAsync("/mis-negocios"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/mis-negocios/{business.Id}/editar")).StatusCode);

        var previous = app.CreateBrowser();
        await Html.LoginAsync(previous, originalEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await previous.GetAsync($"/mis-negocios/{business.Id}/editar")).StatusCode);
        Assert.True(await app.WithDbAsync(db => db.AuditLogs.AnyAsync(a => a.Action == "claim.approve")));
    }

    [Fact]
    public async Task Analytics_deduplicates_views_excludes_owner_and_gates_daily_series_by_plan()
    {
        var adminId = await app.EnsureAdminAsync();
        var ownerEmail = Samples.Email("stats-owner");
        var ownerId = await app.CreateUserAsync(ownerEmail);
        var business = await app.CreateBusinessAsync(ownerId, b => b.WhatsApp = $"31{Random.Shared.Next(10000000, 99999999)}");

        var visitor = app.CreateBrowser();
        visitor.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Pruebas)");
        await visitor.GetStringAsync($"/negocios/{business.Slug}");
        await visitor.GetStringAsync($"/negocios/{business.Slug}");

        var owner = app.CreateBrowser();
        owner.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Pruebas)");
        await Html.LoginAsync(owner, ownerEmail);
        await owner.GetStringAsync($"/negocios/{business.Slug}");

        var bot = app.CreateBrowser();
        bot.DefaultRequestHeaders.UserAgent.ParseAdd("Googlebot/2.1");
        await bot.GetStringAsync($"/negocios/{business.Slug}");

        Assert.Equal(1, await app.WithDbAsync(db => db.BusinessEvents.CountAsync(e => e.BusinessId == business.Id && e.Type == BusinessEventType.View)));

        var beacon = await visitor.PostAsync("/a/evento", new FormUrlEncodedContent(new Dictionary<string, string> { ["businessId"] = business.Id.ToString(), ["type"] = "WhatsAppClick" }));
        Assert.Equal(HttpStatusCode.NoContent, beacon.StatusCode);
        var badType = await visitor.PostAsync("/a/evento", new FormUrlEncodedContent(new Dictionary<string, string> { ["businessId"] = business.Id.ToString(), ["type"] = "View" }));
        Assert.Equal(HttpStatusCode.BadRequest, badType.StatusCode);
        using var crossOrigin = new HttpRequestMessage(HttpMethod.Post, "/a/evento") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["businessId"] = business.Id.ToString(), ["type"] = "PhoneClick" }) };
        crossOrigin.Headers.Add("Origin", "https://evil.example");
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.SendAsync(crossOrigin)).StatusCode);
        Assert.Equal(1, await app.WithDbAsync(db => db.BusinessEvents.CountAsync(e => e.BusinessId == business.Id && e.Type == BusinessEventType.WhatsAppClick)));
        Assert.False(await app.WithDbAsync(db => db.BusinessEvents.AnyAsync(e => e.VisitorHash.Contains("."))));

        var basic = await owner.GetStringAsync($"/mis-negocios/{business.Id}/estadisticas");
        Assert.Contains("Visitas a la ficha", basic);
        Assert.DoesNotContain("Evolución diaria", basic);
        Assert.Contains("Ver planes", basic); // gráfica bloqueada con invitación a mejorar el plan

        await using (var scope = app.Scope())
        {
            var billing = scope.ServiceProvider.GetRequiredService<IBillingService>();
            var proId = await app.WithDbAsync(db => db.SubscriptionPlans.Where(p => p.Code == "profesional").Select(p => p.Id).SingleAsync());
            Assert.True((await billing.RequestSubscriptionAsync(new Actor(ownerId, false), business.Id, proId, 1)).Succeeded);
            var orderId = await app.WithDbAsync(db => db.BillingOrders.Where(o => o.BusinessId == business.Id).Select(o => o.Id).SingleAsync());
            Assert.True((await billing.ConfirmPaymentAsync(new Actor(adminId, true), orderId, new ConfirmPaymentInput { PaymentReference = "STATS" })).Succeeded);
        }

        var advanced = await owner.GetStringAsync($"/mis-negocios/{business.Id}/estadisticas?dias=7");
        Assert.Contains("Evolución diaria", advanced);
        Assert.Contains("últimos 7 días", advanced);

        await using (var scope = app.Scope())
        {
            var global = await scope.ServiceProvider.GetRequiredService<IAnalyticsService>().GetGlobalStatsAsync(30);
            Assert.Equal(30, global.DailyViews.Count);
            Assert.Contains(global.TopBusinesses, t => t.BusinessId == business.Id);
        }
    }

    [Fact]
    public async Task Search_impressions_are_recorded_for_listed_businesses()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("impr"));
        var token = "im" + Guid.NewGuid().ToString("N")[..8];
        var business = await app.CreateBusinessAsync(ownerId, b => b.Name = $"Impresión {token}");
        var client = app.CreateBrowser();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Pruebas)");
        await client.GetStringAsync($"/buscar?q={token}");
        Assert.Equal(1, await app.WithDbAsync(db => db.BusinessEvents.CountAsync(e => e.BusinessId == business.Id && e.Type == BusinessEventType.SearchImpression)));
    }
}
