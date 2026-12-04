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
using LocalBusinessDirectory.Infrastructure.Blog;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Infrastructure.Repositories;
using LocalBusinessDirectory.Infrastructure.Services;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? throw new InvalidOperationException("Configure ConnectionStrings:Default.");

        services.AddSingleton<AuditableInterceptor>();
        services.AddSingleton<QueryMetricsInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.UseNetTopologySuite();
                    npgsql.MigrationsHistoryTable("__ef_migrations_history");
                })
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditableInterceptor>(), sp.GetRequiredService<QueryMetricsInterceptor>())
                .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<DatabaseSeeder>();

        services.AddOptions<EmailOptions>().Bind(configuration.GetSection(EmailOptions.SectionName));
        services.AddMailing(configuration);
        services.PostConfigure<MailingSettings>(mailing =>
        {
            // El sitio público de los correos es el mismo de la aplicación, salvo que se configure aparte.
            if (string.IsNullOrWhiteSpace(configuration["Mailing:SiteUrl"]) && configuration["App:BaseUrl"] is { Length: > 0 } baseUrl)
            {
                mailing.SiteUrl = baseUrl.TrimEnd('/');
            }
        });
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.SectionName));
        services.AddOptions<MaintenanceOptions>().Bind(configuration.GetSection(MaintenanceOptions.SectionName));
        services.AddOptions<SecurityOptions>().Bind(configuration.GetSection(SecurityOptions.SectionName));
        services.AddOptions<BootstrapOptions>().Bind(configuration.GetSection(BootstrapOptions.SectionName));
        services.AddOptions<BillingOptions>().Bind(configuration.GetSection(BillingOptions.SectionName));
        services.AddOptions<AnalyticsOptions>().Bind(configuration.GetSection(AnalyticsOptions.SectionName));
        services.AddOptions<BlogOptions>().Bind(configuration.GetSection(BlogOptions.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        services.AddScoped<ILoginAttemptRepository, LoginAttemptRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUserDataEraser, UserDataEraser>();
        services.AddScoped<IGeographyRepository, GeographyRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IBusinessRepository, BusinessRepository>();
        services.AddScoped<IDirectoryRepository, DirectoryRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IAdminBusinessRepository, AdminBusinessRepository>();
        services.AddScoped<IOwnershipClaimRepository, OwnershipClaimRepository>();
        services.AddScoped<IPlanRepository, PlanRepository>();
        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IAdRepository, AdRepository>();
        services.AddScoped<IEmailRepository, EmailRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<ISeoRepository, SeoRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IBlogRepository, BlogRepository>();
        services.AddSingleton<BlogMarkdownProcessor>();
        services.AddScoped<IBlogIndexer, BlogIndexer>();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<LocalFileStorage>(sp => (LocalFileStorage)sp.GetRequiredService<IFileStorage>());
        services.AddHttpClient<IFreePhotoSource, WikimediaCommonsPhotoSource>(client =>
        {
            // Wikimedia pide un User-Agent que identifique la aplicación (política de uso de la API) y rechaza (429)
            // los que traen una URL local, así que el sitio solo se incluye cuando es un dominio público.
            var site = Uri.TryCreate(configuration["App:BaseUrl"], UriKind.Absolute, out var baseUri) && !baseUri.IsLoopback
                ? $" (+{baseUri.GetLeftPart(UriPartial.Authority)})"
                : string.Empty;
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"NayubaDirectorio/1.0{site}");
            client.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddScoped<IEmailTransport, MailKitEmailTransport>();
        services.AddScoped<IEmailDispatcher, EmailDispatcher>();
        services.AddHostedService<EmailDispatcherHostedService>();
        services.AddHostedService<MaintenanceHostedService>();
        services.AddHostedService<BlogIndexHostedService>();
        return services;
    }
}
