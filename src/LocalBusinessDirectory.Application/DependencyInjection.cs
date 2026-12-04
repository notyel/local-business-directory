using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Seo;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.Application;

/// <summary>Registro de los servicios de la capa.</summary>
public static class DependencyInjection
{
    /// <summary>Registra los servicios de aplicación.</summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>La misma colección, para encadenar llamadas.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ISessionCache, SessionCache>();

        services.AddScoped<IEmailQueue, EmailQueue>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountRecoveryService, AccountRecoveryService>();
        services.AddScoped<IAdminBootstrapService, AdminBootstrapService>();
        services.AddScoped<IExternalAuthService, ExternalAuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IMaintenanceService, MaintenanceService>();

        services.AddScoped<IGeographyService, GeographyService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBusinessService, BusinessService>();
        services.AddScoped<IGalleryService, GalleryService>();
        services.AddScoped<IDirectoryService, DirectoryService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IModerationService, ModerationService>();
        services.AddScoped<IOwnershipClaimService, OwnershipClaimService>();

        services.AddScoped<IPlanLimitService, PlanLimitService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IPlanAdminService, PlanAdminService>();
        services.AddScoped<IAdvertisingService, AdvertisingService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<ISeoService, SeoService>();

        services.AddSingleton<IBlogIndexStatus, BlogIndexStatus>();
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<IBlogTokenProvider, PlanBlogTokenProvider>();
        return services;
    }
}
