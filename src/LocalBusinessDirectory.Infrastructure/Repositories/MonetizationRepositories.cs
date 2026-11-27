using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

public sealed class PlanRepository(AppDbContext db) : IPlanRepository
{
    public async Task<IReadOnlyList<SubscriptionPlan>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default) =>
        await db.SubscriptionPlans.Where(p => !activeOnly || p.IsActive).OrderBy(p => p.SortOrder).ToListAsync(cancellationToken);

    public Task<SubscriptionPlan?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<SubscriptionPlan> GetDefaultAsync(CancellationToken cancellationToken = default) =>
        await db.SubscriptionPlans.AsNoTracking().FirstOrDefaultAsync(p => p.IsDefault, cancellationToken)
        ?? throw new InvalidOperationException("No existe un plan predeterminado. Ejecute la semilla de la base de datos.");

    public Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken cancellationToken = default) =>
        db.SubscriptionPlans.AnyAsync(p => p.Code == code && (excludeId == null || p.Id != excludeId), cancellationToken);

    public void Add(SubscriptionPlan plan) => db.SubscriptionPlans.Add(plan);

    public async Task<IReadOnlyList<FeaturedOffer>> ListOffersAsync(bool activeOnly, CancellationToken cancellationToken = default) =>
        await db.FeaturedOffers.Where(o => !activeOnly || o.IsActive).OrderBy(o => o.Scope).ThenBy(o => o.DurationDays).ToListAsync(cancellationToken);

    public Task<FeaturedOffer?> FindOfferAsync(int id, CancellationToken cancellationToken = default) =>
        db.FeaturedOffers.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void AddOffer(FeaturedOffer offer) => db.FeaturedOffers.Add(offer);
}

public sealed class BillingRepository(AppDbContext db) : IBillingRepository
{
    public void AddOrder(BillingOrder order) => db.BillingOrders.Add(order);

    public void AddSubscription(BusinessSubscription subscription) => db.BusinessSubscriptions.Add(subscription);

    public void AddFeatured(FeaturedListing listing) => db.FeaturedListings.Add(listing);

    public Task<BillingOrder?> FindOrderAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.BillingOrders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<BusinessSubscription?> FindSubscriptionByOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        db.BusinessSubscriptions.FirstOrDefaultAsync(s => s.OrderId == orderId, cancellationToken);

    public Task<FeaturedListing?> FindFeaturedByOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        db.FeaturedListings.Include(f => f.Offer).FirstOrDefaultAsync(f => f.OrderId == orderId, cancellationToken);

    public Task<SubscriptionPlan?> GetCurrentPlanAsync(Guid businessId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.BusinessSubscriptions.AsNoTracking()
            .Where(s => s.BusinessId == businessId && s.Status == EntitlementStatus.Active && s.StartsAt <= utcNow && s.EndsAt > utcNow)
            .OrderByDescending(s => s.Plan.SearchBoost).ThenByDescending(s => s.Plan.MaxGalleryPhotos)
            .Select(s => s.Plan)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<DateTime?> GetCurrentSubscriptionEndAsync(Guid businessId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.BusinessSubscriptions.AsNoTracking()
            .Where(s => s.BusinessId == businessId && s.Status == EntitlementStatus.Active && s.StartsAt <= utcNow && s.EndsAt > utcNow)
            .OrderByDescending(s => s.Plan.SearchBoost).ThenByDescending(s => s.EndsAt)
            .Select(s => s.EndsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<DateTime?> GetLatestActiveSubscriptionEndAsync(Guid businessId, int planId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.BusinessSubscriptions.AsNoTracking()
            .Where(s => s.BusinessId == businessId && s.PlanId == planId && s.Status == EntitlementStatus.Active && s.EndsAt > utcNow)
            .MaxAsync(s => s.EndsAt, cancellationToken);

    public Task<DateTime?> GetLatestActiveFeaturedEndAsync(Guid businessId, FeaturedScope scope, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.FeaturedListings.AsNoTracking()
            .Where(f => f.BusinessId == businessId && f.Scope == scope && f.Status == EntitlementStatus.Active && f.EndsAt > utcNow)
            .MaxAsync(f => f.EndsAt, cancellationToken);

    public Task<bool> HasPendingSubscriptionAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        db.BusinessSubscriptions.AnyAsync(s => s.BusinessId == businessId && s.Status == EntitlementStatus.PendingPayment, cancellationToken);

    public async Task<IReadOnlyList<SubscriptionRow>> ListSubscriptionsAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        (await db.BusinessSubscriptions.AsNoTracking().Where(s => s.BusinessId == businessId).OrderByDescending(s => s.CreatedAt)
            .Select(s => new { s.Id, PlanName = s.Plan.Name, s.Months, s.Status, s.StartsAt, s.EndsAt, s.Order.Number }).ToListAsync(cancellationToken))
        .Select(s => new SubscriptionRow(s.Id, s.PlanName, s.Months, s.Status, s.StartsAt, s.EndsAt, BillingOrder.FormatNumber(s.Number))).ToList();

    public async Task<IReadOnlyList<FeaturedRow>> ListFeaturedAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        (await db.FeaturedListings.AsNoTracking().Where(f => f.BusinessId == businessId).OrderByDescending(f => f.CreatedAt)
            .Select(f => new { f.Id, OfferName = f.Offer.Name, f.Scope, f.Status, f.StartsAt, f.EndsAt, f.Order.Number }).ToListAsync(cancellationToken))
        .Select(f => new FeaturedRow(f.Id, f.OfferName, f.Scope, f.Status, f.StartsAt, f.EndsAt, BillingOrder.FormatNumber(f.Number))).ToList();

    public async Task<IReadOnlyList<OrderRow>> ListOrdersForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        (await OrderRows(db.BillingOrders.AsNoTracking().Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAt)).ToListAsync(cancellationToken))
        .Select(ToRow).ToList();

    public async Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var orders = db.BillingOrders.AsNoTracking();
        if (status is not null)
        {
            orders = orders.Where(o => o.Status == status);
        }

        if (kind is not null)
        {
            orders = orders.Where(o => o.Kind == kind);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var digits = new string(query.Where(char.IsDigit).ToArray());
            var pattern = QueryableExtensions.LikePattern(query);
            if (long.TryParse(digits, out var number) && digits.Length > 0)
            {
                orders = orders.Where(o => o.Number == number || EF.Functions.ILike(o.Description, pattern));
            }
            else
            {
                orders = orders.Where(o => EF.Functions.ILike(o.Description, pattern) || (o.PaymentReference != null && EF.Functions.ILike(o.PaymentReference, pattern)));
            }
        }

        var page1 = await OrderRows(orders.OrderByDescending(o => o.CreatedAt)).ToPagedAsync(page, pageSize, cancellationToken);
        return new PagedResult<OrderRow>(page1.Items.Select(ToRow).ToList(), page1.Page, page1.PageSize, page1.TotalCount);
    }

    public Task<int> ExpireSubscriptionsAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.BusinessSubscriptions.Where(s => s.Status == EntitlementStatus.Active && s.EndsAt <= utcNow)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, EntitlementStatus.Expired), cancellationToken);

    public Task<int> ExpireFeaturedAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.FeaturedListings.Where(f => f.Status == EntitlementStatus.Active && f.EndsAt <= utcNow)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, EntitlementStatus.Expired), cancellationToken);

    public async Task<IReadOnlyList<BusinessSubscription>> ListExpiringUnnotifiedAsync(DateTime utcNow, DateTime untilUtc, CancellationToken cancellationToken = default) =>
        await db.BusinessSubscriptions.Include(s => s.Business).Include(s => s.Plan)
            .Where(s => s.Status == EntitlementStatus.Active && s.ExpiryNotifiedAt == null && s.EndsAt > utcNow && s.EndsAt <= untilUtc &&
                        !db.BusinessSubscriptions.Any(n => n.BusinessId == s.BusinessId && n.Status == EntitlementStatus.Active && n.StartsAt >= s.EndsAt))
            .ToListAsync(cancellationToken);

    private sealed record RawOrder(Guid Id, long Number, OrderKind Kind, string Description, long AmountCop, OrderStatus Status, DateTime CreatedAt, DateTime? PaidAt, string? BusinessName, string? BusinessSlug, string UserEmail, PaymentMethod? PaymentMethod, string? PaymentReference);

    private IQueryable<RawOrder> OrderRows(IQueryable<BillingOrder> orders) =>
        orders.Select(o => new RawOrder(o.Id, o.Number, o.Kind, o.Description, o.AmountCop, o.Status, o.CreatedAt, o.PaidAt,
            o.Business != null ? o.Business.Name : null, o.Business != null ? o.Business.Slug : null,
            db.Users.Where(u => u.Id == o.UserId).Select(u => u.Email).First(), o.PaymentMethod, o.PaymentReference));

    private static OrderRow ToRow(RawOrder o) =>
        new(o.Id, BillingOrder.FormatNumber(o.Number), o.Kind, o.Description, o.AmountCop, o.Status, o.CreatedAt, o.PaidAt, o.BusinessName, o.BusinessSlug, o.UserEmail, o.PaymentMethod, o.PaymentReference);
}

public sealed class AdRepository(AppDbContext db) : EfRepository<AdCampaign>(db), IAdRepository
{
    public Task<AdCampaign?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.AdCampaigns.Include(a => a.AdvertiserBusiness).Include(a => a.Order).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default) =>
        (await Db.AdCampaigns.AsNoTracking().OrderByDescending(a => a.CreatedAt)
            .Select(a => new { a.Id, a.AdvertiserName, a.Title, a.Slot, a.Status, a.StartsAt, a.EndsAt, a.Impressions, a.Clicks, OrderNumber = a.Order != null ? (long?)a.Order.Number : null, OrderStatus = a.Order != null ? (OrderStatus?)a.Order.Status : null, a.ImageKey })
            .ToListAsync(cancellationToken))
        .Select(a => new AdCampaignRow(a.Id, a.AdvertiserName, a.Title, a.Slot, a.Status, a.StartsAt, a.EndsAt, a.Impressions, a.Clicks,
            a.OrderNumber is { } n ? BillingOrder.FormatNumber(n) : null, a.OrderStatus, a.ImageKey))
        .ToList();

    public Task<AdCampaign?> PickAsync(AdContext context, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var categoryIds = context.CategoryIds ?? [];
        var hasCategories = categoryIds.Count > 0;
        return Db.AdCampaigns.AsNoTracking()
            .Where(a => a.Slot == context.Slot && a.Status == AdStatus.Active && a.StartsAt <= utcNow && a.EndsAt > utcNow &&
                        (a.Order == null || a.Order.Status == OrderStatus.Paid) &&
                        (a.DepartmentCode == null || a.DepartmentCode == context.DepartmentCode) &&
                        (a.CategoryId == null || (hasCategories && categoryIds.Contains(a.CategoryId.Value))))
            .OrderBy(a => EF.Functions.Random())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task IncrementImpressionsAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.AdCampaigns.Where(a => a.Id == id).ExecuteUpdateAsync(s => s.SetProperty(a => a.Impressions, a => a.Impressions + 1), cancellationToken);

    public async Task<string?> RegisterClickAsync(Guid id, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var target = await Db.AdCampaigns.AsNoTracking()
            .Where(a => a.Id == id && a.Status == AdStatus.Active && a.StartsAt <= utcNow && a.EndsAt > utcNow)
            .Select(a => a.TargetUrl).FirstOrDefaultAsync(cancellationToken);
        if (target is not null)
        {
            await Db.AdCampaigns.Where(a => a.Id == id).ExecuteUpdateAsync(s => s.SetProperty(a => a.Clicks, a => a.Clicks + 1), cancellationToken);
        }

        return target;
    }

    public Task<int> EndExpiredAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        Db.AdCampaigns.Where(a => (a.Status == AdStatus.Active || a.Status == AdStatus.Paused) && a.EndsAt <= utcNow)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, AdStatus.Ended), cancellationToken);
}
