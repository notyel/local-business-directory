using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Implementations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LocalBusinessDirectory.Mailing.Extensions;

/// <summary>Registro de la librería de correo.</summary>
public static class MailingServiceCollectionExtensions
{
    /// <summary>
    /// Registra la librería de correo. Lee <c>SmtpSettings</c> (servidor) y <c>Mailing</c> (marca y contacto).
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <returns>La misma colección, para encadenar llamadas.</returns>
    public static IServiceCollection AddMailing(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SmtpSettings>().Bind(configuration.GetSection(SmtpSettings.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<MailingSettings>().Bind(configuration.GetSection(MailingSettings.SectionName)).ValidateDataAnnotations().ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IMailFactory, MailFactory>();
        services.TryAddSingleton<ITemplateRenderer, TemplateRenderer>();
        services.TryAddSingleton<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
