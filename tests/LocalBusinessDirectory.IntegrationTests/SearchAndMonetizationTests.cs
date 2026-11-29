using System.Net;
using System.Xml.Linq;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>US-014, US-015, US-020, US-021, US-022, US-023.</summary>
[Collection(AppCollection.Name)]
public sealed class SearchAndMonetizationTests(TestApp app)
{
    private static string Token() => "tk" + Guid.NewGuid().ToString("N")[..8];

    private async Task<SearchResultDto> SearchAsync(SearchCriteria criteria)
    {
        await using var scope = app.Scope();
        return await scope.ServiceProvider.GetRequiredService<IDirectoryService>().SearchAsync(criteria);
    }

    [Fact]
    public async Task Full_text_search_ignores_accents_and_matches_services_and_names()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("fts"));
        var token = Token();
        var bakery = await app.CreateBusinessAsync(ownerId, b => b.Name = $"Panadería La Espiga {token}");
        var html = await app.CreateBrowser().GetStringAsync($"/buscar?q=panaderia+{token}");
        Assert.Contains($"/negocios/{bakery.Slug}", html);

        await using (var scope = app.Scope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IBusinessService>();
            Assert.True((await service.AddServiceAsync(new Actor(ownerId, false), bakery.Id, new ServiceInput { Name = $"Croissant mantequilla {token}x" })).Succeeded);
        }

        var byService = await SearchAsync(new SearchCriteria { Query = $"croissant {token}x" });
        Assert.Contains(byService.Results.Items, i => i.Id == bakery.Id);

        var partial = await SearchAsync(new SearchCriteria { Query = token[..6] });
        Assert.Contains(partial.Results.Items, i => i.Id == bakery.Id); // coincidencia parcial por nombre (trigramas/ILIKE)
    }

    [Fact]
    public async Task Parent_category_includes_children_and_filters_keep_in_pagination()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("cat"));
        var token = Token();
        var restaurantId = await app.CategoryIdAsync("restaurantes");
        for (var i = 0; i < 21; i++)
        {
            await app.CreateBusinessAsync(ownerId, b => { b.Name = $"Restaurante {token} {i}"; b.PrimaryCategoryId = restaurantId; b.Latitude = 10.40 + i * 0.002; b.Longitude = -75.50; }, asAdmin: true);
        }

        var result = await SearchAsync(new SearchCriteria { Query = token, Category = "restaurantes-y-comida" });
        Assert.Equal(21, result.Results.TotalCount);
        Assert.Equal(2, result.Results.TotalPages);

        var other = await SearchAsync(new SearchCriteria { Query = token, Category = "salud" });
        Assert.Equal(0, other.Results.TotalCount);

        var html = await app.CreateBrowser().GetStringAsync($"/buscar?q={token}&categoria=restaurantes-y-comida");
        Assert.Contains($"q={token}", html);
        Assert.Contains("categoria=restaurantes-y-comida", html);
        Assert.Contains("pagina=2", html);

        var outOfRange = await SearchAsync(new SearchCriteria { Query = token, Page = 50 });
        Assert.Empty(outOfRange.Results.Items);
        var normalized = await SearchAsync(new SearchCriteria { Query = token, Page = -3, PageSize = 500 });
        Assert.Equal(1, normalized.Results.Page);
        Assert.Equal(50, normalized.Results.PageSize);
    }

    [Fact]
    public async Task Open_now_filter_uses_colombia_time_and_department_filter_restricts_location()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("open"));
        var token = Token();
        var business = await app.CreateBusinessAsync(ownerId, b => b.Name = $"Tienda abierta {token}");
        await using (var scope = app.Scope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IBusinessService>();
            var hours = Enum.GetValues<DayOfWeek>().Select(d => new HourIntervalInput { Day = d, OpensAt = new TimeOnly(8, 0), ClosesAt = new TimeOnly(18, 0) }).ToList();
            Assert.True((await service.SaveWeeklyHoursAsync(new Actor(ownerId, false), business.Id, hours)).Succeeded);
        }

        var today = DateTime.UtcNow.Date;
        try
        {
            app.Clock.Fixed = today.AddHours(15); // 10:00 en Bogotá
            var open = await SearchAsync(new SearchCriteria { Query = token, OpenNow = true });
            Assert.Single(open.Results.Items);
            Assert.Equal(OpenState.Open, open.Results.Items[0].OpenState);

            app.Clock.Fixed = today.AddDays(1).AddHours(2); // 21:00 en Bogotá
            var closed = await SearchAsync(new SearchCriteria { Query = token, OpenNow = true });
            Assert.Empty(closed.Results.Items);
        }
        finally
        {
            app.Clock.Fixed = null;
        }

        Assert.Single((await SearchAsync(new SearchCriteria { Query = token, Department = "13" })).Results.Items);
        Assert.Empty((await SearchAsync(new SearchCriteria { Query = token, Department = "05" })).Results.Items);
        Assert.Empty((await SearchAsync(new SearchCriteria { Query = token, Municipality = "08001" })).Results.Items);
    }

    [Fact]
    public async Task Geo_search_filters_by_radius_and_orders_by_distance()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("geo"));
        var token = Token();
        var near = await app.CreateBusinessAsync(ownerId, b => { b.Name = $"Cerca {token}"; b.Latitude = 10.4240; b.Longitude = -75.5480; });
        var mid = await app.CreateBusinessAsync(ownerId, b => { b.Name = $"Medio {token}"; b.Latitude = 10.4000; b.Longitude = -75.5200; });
        var barranquilla = await app.CreateBusinessAsync(ownerId, b =>
        {
            b.Name = $"Lejos {token}";
            b.DepartmentCode = "08";
            b.MunicipalityCode = "08001";
            b.Latitude = 10.9685;
            b.Longitude = -74.7813;
        });

        var result = await SearchAsync(new SearchCriteria { Query = token, Lat = 10.4236, Lng = -75.5486, RadiusKm = 5, Sort = SearchSort.Distance });
        var ids = result.Results.Items.Select(i => i.Id).ToList();
        Assert.Equal([near.Id, mid.Id], ids);
        Assert.True(result.Results.Items[0].DistanceMeters < result.Results.Items[1].DistanceMeters);
        Assert.DoesNotContain(barranquilla.Id, ids);
        Assert.Equal(5, result.RadiusKm);

        var normalizedRadius = await SearchAsync(new SearchCriteria { Query = token, Lat = 10.4236, Lng = -75.5486, RadiusKm = 7 });
        Assert.Equal(5, normalizedRadius.RadiusKm);

        var outside = await SearchAsync(new SearchCriteria { Query = token, Lat = 40.4, Lng = -3.7, RadiusKm = 5 });
        Assert.True(outside.GeoIgnored);
        Assert.Equal(3, outside.Results.TotalCount);

        var html = await app.CreateBrowser().GetStringAsync($"/buscar?q={token}&lat=10.4236&lng=-75.5486&radio=5&orden=Distance");
        Assert.Contains("a menos de 5 km", html);
        Assert.Contains(" m</span>", html);
    }

    [Fact]
    public async Task Geography_queries_use_the_gist_index()
    {
        var plan = await app.WithDbAsync(async db =>
        {
            await db.Database.OpenConnectionAsync();
            try
            {
                await db.Database.ExecuteSqlRawAsync("SET enable_seqscan = off");
                var rows = await db.Database.SqlQueryRaw<string>(
                    "EXPLAIN SELECT id FROM businesses WHERE ST_DWithin(location, ST_SetSRID(ST_MakePoint(-75.5486, 10.4236), 4326)::geography, 5000)").ToListAsync();
                return string.Join('\n', rows);
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync("RESET enable_seqscan");
                await db.Database.CloseConnectionAsync();
            }
        });
        Assert.Contains("ix_businesses_location", plan);
    }

    [Fact]
    public async Task Map_view_and_partial_results_endpoint_render()
    {
        var page = await app.CreateBrowser().GetAsync("/buscar?vista=mapa");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var partial = await app.CreateBrowser().GetStringAsync("/buscar/resultados?lat=10.42&lng=-75.54&radio=10&vista=mapa");
        Assert.Contains("data-markers", partial);
        Assert.DoesNotContain("<html", partial);
    }

    [Fact]
    public async Task Subscription_order_is_activated_by_admin_payment_and_expires_with_maintenance()
    {
        var adminId = await app.EnsureAdminAsync();
        var ownerEmail = Samples.Email("sub");
        var ownerId = await app.CreateUserAsync(ownerEmail);
        var business = await app.CreateBusinessAsync(ownerId);
        var owner = new Actor(ownerId, false);

        await using var scope = app.Scope();
        var billing = scope.ServiceProvider.GetRequiredService<IBillingService>();
        var limits = scope.ServiceProvider.GetRequiredService<IPlanLimitService>();
        var proId = await app.WithDbAsync(db => db.SubscriptionPlans.Where(p => p.Code == "profesional").Select(p => p.Id).SingleAsync());

        Assert.Equal("Gratis", (await limits.GetForBusinessAsync(business.Id)).PlanName);
        var order = await billing.RequestSubscriptionAsync(owner, business.Id, proId, 3);
        Assert.True(order.Succeeded, order.FirstError);
        Assert.StartsWith("ORD-", order.Value);
        Assert.False((await billing.RequestSubscriptionAsync(owner, business.Id, proId, 1)).Succeeded); // una pendiente a la vez

        var orderEntity = await app.WithDbAsync(db => db.BillingOrders.SingleAsync(o => o.BusinessId == business.Id && o.Kind == OrderKind.Subscription));
        Assert.Equal(OrderStatus.Pending, orderEntity.Status);
        Assert.Equal(49_900 * 3, orderEntity.AmountCop);
        Assert.True(await app.WithDbAsync(db => db.EmailMessages.AnyAsync(m => m.ToAddress == ownerEmail && m.Subject.Contains(order.Value!))));

        // Confirmación administrativa por HTTP.
        var admin = app.CreateBrowser();
        await Html.LoginAsync(admin, TestApp.AdminEmail);
        var confirm = await Html.PostFormAsync(admin, "/admin/facturacion", $"/admin/facturacion/ordenes/{orderEntity.Id}/confirmar", new Dictionary<string, string>
        {
            ["PaymentMethod"] = "BankTransfer",
            ["PaymentReference"] = "TRX-123"
        });
        Assert.Equal(HttpStatusCode.Redirect, confirm.StatusCode);

        var subscription = await app.WithDbAsync(db => db.BusinessSubscriptions.SingleAsync(s => s.OrderId == orderEntity.Id));
        Assert.Equal(EntitlementStatus.Active, subscription.Status);
        Assert.Equal(subscription.StartsAt!.Value.AddMonths(3), subscription.EndsAt);
        var current = await limits.GetForBusinessAsync(business.Id);
        Assert.Equal("Profesional", current.PlanName);
        Assert.Equal(20, current.MaxGalleryPhotos);
        Assert.True(await app.WithDbAsync(db => db.AuditLogs.AnyAsync(a => a.Action == "billing.confirm-payment" && a.UserId == adminId)));
        await using (var fresh = app.Scope())
        {
            var again = await fresh.ServiceProvider.GetRequiredService<IBillingService>().ConfirmPaymentAsync(new Actor(adminId, true), orderEntity.Id, new ConfirmPaymentInput { PaymentReference = "otra" });
            Assert.False(again.Succeeded);
        }

        // Aviso de vencimiento y expiración.
        try
        {
            app.Clock.Fixed = subscription.EndsAt!.Value.AddDays(-3);
            await using (var job = app.Scope())
            {
                var notice = await job.ServiceProvider.GetRequiredService<IMaintenanceService>().RunAsync();
                Assert.True(notice.ExpiryNotices >= 1);
            }

            Assert.True(await app.WithDbAsync(db => db.EmailMessages.AnyAsync(m => m.ToAddress == ownerEmail && m.Subject.Contains("vence pronto"))));
            app.Clock.Fixed = subscription.EndsAt!.Value.AddMinutes(1);
            await using var expiryJob = app.Scope();
            var report = await expiryJob.ServiceProvider.GetRequiredService<IMaintenanceService>().RunAsync();
            Assert.True(report.ExpiredSubscriptions >= 1);
        }
        finally
        {
            app.Clock.Fixed = null;
        }

        Assert.Equal(EntitlementStatus.Expired, await app.WithDbAsync(db => db.BusinessSubscriptions.Where(s => s.Id == subscription.Id).Select(s => s.Status).SingleAsync()));
        await using var after = app.Scope();
        Assert.Equal("Gratis", (await after.ServiceProvider.GetRequiredService<IPlanLimitService>().GetForBusinessAsync(business.Id)).PlanName);
    }

    [Fact]
    public async Task Cancelling_an_order_cancels_its_pending_subscription()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("cancel"));
        var business = await app.CreateBusinessAsync(ownerId);
        await using var scope = app.Scope();
        var billing = scope.ServiceProvider.GetRequiredService<IBillingService>();
        var premiumId = await app.WithDbAsync(db => db.SubscriptionPlans.Where(p => p.Code == "premium").Select(p => p.Id).SingleAsync());
        Assert.True((await billing.RequestSubscriptionAsync(new Actor(ownerId, false), business.Id, premiumId, 1)).Succeeded);
        var orderId = await app.WithDbAsync(db => db.BillingOrders.Where(o => o.BusinessId == business.Id).Select(o => o.Id).SingleAsync());

        var strangerId = await app.CreateUserAsync(Samples.Email("stranger"));
        Assert.Equal(ResultStatus.NotFound, (await billing.CancelOrderAsync(new Actor(strangerId, false), orderId, null)).Status);
        Assert.True((await billing.CancelOrderAsync(new Actor(ownerId, false), orderId, null)).Succeeded);
        Assert.Equal(EntitlementStatus.Cancelled, await app.WithDbAsync(db => db.BusinessSubscriptions.Where(s => s.OrderId == orderId).Select(s => s.Status).SingleAsync()));
    }

    [Fact]
    public async Task Municipal_featured_listing_appears_only_in_its_municipality_and_is_not_duplicated()
    {
        var adminId = await app.EnsureAdminAsync();
        var ownerId = await app.CreateUserAsync(Samples.Email("featured"));
        var token = Token();
        var featured = await app.CreateBusinessAsync(ownerId, b => b.Name = $"Destacado {token}");
        await app.CreateBusinessAsync(ownerId, b => { b.Name = $"Normal {token}"; b.Latitude = 10.41; b.Longitude = -75.53; });

        await using var scope = app.Scope();
        var billing = scope.ServiceProvider.GetRequiredService<IBillingService>();
        var offerId = await app.WithDbAsync(db => db.FeaturedOffers.Where(o => o.Scope == FeaturedScope.Municipality && o.DurationDays == 7).Select(o => o.Id).FirstAsync());
        Assert.True((await billing.RequestFeaturedAsync(new Actor(ownerId, false), featured.Id, offerId)).Succeeded);
        var orderId = await app.WithDbAsync(db => db.BillingOrders.Where(o => o.BusinessId == featured.Id && o.Kind == OrderKind.Featured).Select(o => o.Id).SingleAsync());

        var before = await SearchAsync(new SearchCriteria { Query = token, Municipality = "13001" });
        Assert.Empty(before.Featured);

        Assert.True((await billing.ConfirmPaymentAsync(new Actor(adminId, true), orderId, new ConfirmPaymentInput { PaymentReference = "F-1" })).Succeeded);
        var inMunicipality = await SearchAsync(new SearchCriteria { Query = token, Municipality = "13001" });
        Assert.Single(inMunicipality.Featured);
        Assert.Equal(featured.Id, inMunicipality.Featured[0].Id);
        Assert.DoesNotContain(inMunicipality.Results.Items, i => i.Id == featured.Id);

        var otherMunicipality = await SearchAsync(new SearchCriteria { Query = token, Municipality = "13430" });
        Assert.Empty(otherMunicipality.Featured);
        var national = await SearchAsync(new SearchCriteria { Query = token });
        Assert.Empty(national.Featured);

        var html = await app.CreateBrowser().GetStringAsync($"/buscar?q={token}&municipio=13001");
        Assert.Contains(">Destacados · patrocinado<", html);

        try
        {
            app.Clock.Fixed = DateTime.UtcNow.AddDays(8);
            Assert.Empty((await SearchAsync(new SearchCriteria { Query = token, Municipality = "13001" })).Featured);
        }
        finally
        {
            app.Clock.Fixed = null;
        }
    }

    [Fact]
    public async Task Ads_are_targeted_count_impressions_and_clicks_and_end_after_validity()
    {
        var adminId = await app.EnsureAdminAsync();
        await using var scope = app.Scope();
        var ads = scope.ServiceProvider.GetRequiredService<IAdvertisingService>();
        var actor = new Actor(adminId, true);
        var title = Samples.UniqueName("Anuncio Bolívar");
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        var saved = await ads.SaveAsync(actor, null, new AdCampaignInput
        {
            AdvertiserName = "Anunciante QA",
            Title = title,
            TargetUrl = "https://anunciante.example/promo",
            Slot = AdSlot.HomeBanner,
            DepartmentCode = "13",
            StartsOn = today,
            EndsOn = today.AddDays(5),
            PriceCop = 100_000
        });
        Assert.True(saved.Succeeded, saved.FirstError);
        var activateUnpaid = await ads.SetStatusAsync(actor, saved.Value, AdStatus.Active);
        Assert.False(activateUnpaid.Succeeded); // la orden de cobro no está pagada

        var orderId = await app.WithDbAsync(db => db.AdCampaigns.Where(a => a.Id == saved.Value).Select(a => a.OrderId!.Value).SingleAsync());
        Assert.True((await scope.ServiceProvider.GetRequiredService<IBillingService>().ConfirmPaymentAsync(actor, orderId, new ConfirmPaymentInput { PaymentReference = "AD-1" })).Succeeded);
        Assert.True((await ads.SetStatusAsync(actor, saved.Value, AdStatus.Active)).Succeeded);

        Assert.Equal(title, (await ads.ServeAsync(new AdContext(AdSlot.HomeBanner, "13", null)))?.Title);
        Assert.NotEqual(title, (await ads.ServeAsync(new AdContext(AdSlot.HomeBanner, "05", null)))?.Title);
        Assert.Null(await ads.ServeAsync(new AdContext(AdSlot.BusinessDetail, "13", null)) is { } other && other.Title == title ? other : null);

        var click = await app.CreateBrowser().GetAsync($"/anuncios/{saved.Value}/clic");
        Assert.Equal(HttpStatusCode.Redirect, click.StatusCode);
        Assert.Equal("https://anunciante.example/promo", click.Headers.Location!.ToString());
        var stats = await app.WithDbAsync(db => db.AdCampaigns.AsNoTracking().SingleAsync(a => a.Id == saved.Value));
        Assert.True(stats.Impressions >= 1);
        Assert.Equal(1, stats.Clicks);

        try
        {
            app.Clock.Fixed = DateTime.UtcNow.AddDays(7);
            await scope.ServiceProvider.GetRequiredService<IMaintenanceService>().RunAsync();
            Assert.Equal(AdStatus.Ended, await app.WithDbAsync(db => db.AdCampaigns.Where(a => a.Id == saved.Value).Select(a => a.Status).SingleAsync()));
            Assert.Equal(HttpStatusCode.NotFound, (await app.CreateBrowser().GetAsync($"/anuncios/{saved.Value}/clic")).StatusCode);
        }
        finally
        {
            app.Clock.Fixed = null;
        }

        var invalid = await ads.SaveAsync(actor, null, new AdCampaignInput { AdvertiserName = "X", Title = "Malo", TargetUrl = "http://inseguro.example", StartsOn = today, EndsOn = today.AddDays(-1) });
        Assert.False(invalid.Succeeded);
    }

    [Fact]
    public async Task Sitemap_robots_and_directory_landing_pages()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("seo"));
        var published = await app.CreateBusinessAsync(ownerId);
        var suspended = await app.CreateBusinessAsync(ownerId, b => { b.Latitude = 10.39; b.Longitude = -75.49; });
        await app.WithDbAsync(async db =>
        {
            var entity = await db.Businesses.SingleAsync(b => b.Id == suspended.Id);
            entity.Status = BusinessStatus.Suspended;
            await db.SaveChangesAsync();
        });
        using (var scope = app.Services.CreateScope())
        {
            (scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>() as Microsoft.Extensions.Caching.Memory.MemoryCache)?.Clear();
        }

        var client = app.CreateBrowser();
        var robots = await client.GetStringAsync("/robots.txt");
        Assert.Contains("Sitemap: https://localhost/sitemap.xml", robots);
        Assert.Contains("Disallow: /admin", robots);

        var index = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        var sitemapLocs = index.Descendants().Where(e => e.Name.LocalName == "loc").Select(e => e.Value).ToList();
        Assert.Contains("https://localhost/sitemaps/directorio.xml", sitemapLocs);
        Assert.Contains("https://localhost/sitemaps/negocios-1.xml", sitemapLocs);

        var businesses = XDocument.Parse(await client.GetStringAsync("/sitemaps/negocios-1.xml"));
        var urls = businesses.Descendants().Where(e => e.Name.LocalName == "loc").Select(e => e.Value).ToList();
        Assert.Contains($"https://localhost/negocios/{published.Slug}", urls);
        Assert.DoesNotContain($"https://localhost/negocios/{suspended.Slug}", urls);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/sitemaps/negocios-99.xml")).StatusCode);

        var directory = XDocument.Parse(await client.GetStringAsync("/sitemaps/directorio.xml"));
        Assert.Contains(directory.Descendants().Where(e => e.Name.LocalName == "loc"), e => e.Value == "https://localhost/directorio/bolivar/cartagena-de-indias");
        Assert.Contains(directory.Descendants().Where(e => e.Name.LocalName == "loc"), e => e.Value == "https://localhost/planes");

        // GEO: resumen para asistentes de IA con los precios vigentes de los planes.
        var llms = await client.GetStringAsync("/llms.txt");
        Assert.StartsWith("# ", llms);
        Assert.Contains("https://localhost/planes", llms);
        Assert.Contains("COP/mes", llms);

        // Planes: precio en el título y datos estructurados de servicio, ofertas y preguntas frecuentes.
        var plansPage = await client.GetStringAsync("/planes");
        Assert.Contains("<title>Planes y precios para negocios: desde $", plansPage);
        Assert.Contains("\"@type\":\"Service\"", plansPage);
        Assert.Contains("\"@type\":\"FAQPage\"", plansPage);
        Assert.Contains("\"unitCode\":\"MON\"", plansPage);
        Assert.Contains("\"@type\":\"Organization\"", plansPage);
        Assert.Contains("og:image\" content=\"https://localhost/img/og/planes.png\"", plansPage);

        var landing = await client.GetStringAsync("/directorio/bolivar/cartagena-de-indias");
        Assert.Contains("Negocios en Cartagena de Indias, Bolívar", landing);
        Assert.Contains("\"@type\":\"BreadcrumbList\"", landing);
        Assert.Contains("\"@type\":\"CollectionPage\"", landing);
        Assert.Contains("\"@type\":\"ItemList\"", landing);
        Assert.Contains("<link rel=\"canonical\" href=\"https://localhost/directorio/bolivar/cartagena-de-indias\"", landing);
        Assert.Equal(1, landing.Split("rel=\"canonical\"").Length - 1);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/directorio/bolivar/cartagena-de-indias/restaurantes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/directorio/bolivar")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/directorio")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/directorio/no-existe")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/directorio/bolivar/no-existe")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/categorias/no-existe")).StatusCode);

        var privatePage = await client.GetStringAsync("/cuenta/ingresar");
        Assert.Contains("<meta name=\"robots\" content=\"noindex\"", privatePage);
    }
}
