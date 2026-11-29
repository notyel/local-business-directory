using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Implementations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LocalBusinessDirectory.Mailing.Extensions;

public static class MailingServiceCollectionExtensions
{
    /// <summary>
    /// Registra la librería de correo. Lee <c>SmtpSettings</c> (servidor) y <c>Mailing</c> (marca y contacto).
    /// </summary>
    public static IServiceCollection AddMailing(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SmtpSettings>().Bind(configuration.GetSection(SmtpSettings.SectionName));
        services.AddOptions<MailingSettings>().Bind(configuration.GetSection(MailingSettings.SectionName));

        services.TryAddSingleton<IMailFactory, MailFactory>();
        services.TryAddSingleton<ITemplateRenderer, TemplateRenderer>();
        services.TryAddSingleton<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
