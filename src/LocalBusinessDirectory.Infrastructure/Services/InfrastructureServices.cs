using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Operations;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LocalBusinessDirectory.Infrastructure.Services;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string FromAddress { get; set; } = "no-responder@directorio.local";
    public string FromName { get; set; } = EmailTemplates.SiteName;
    public string PickupDirectory { get; set; } = "App_Data/mail";
    public int DispatchIntervalSeconds { get; set; } = 10;
    public bool DispatcherEnabled { get; set; } = true;
    public SmtpOptions Smtp { get; set; } = new();
}

public sealed class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? UserName { get; set; }
    public string? Password { get; set; }

    /// <summary>StartTls (587) o SslOnConnect (465).</summary>
    public string Security { get; set; } = "StartTls";
}

/// <summary>Envía por SMTP (MailKit) si hay servidor configurado; si no, escribe archivos .eml (desarrollo).</summary>
public sealed class MailKitEmailTransport(IOptions<EmailOptions> options, IHostEnvironment environment) : IEmailTransport
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.ToAddress));
        mime.Subject = message.Subject;
        mime.MessageId = $"{message.Id:N}@{settings.FromAddress.Split('@').Last()}";
        mime.Body = new BodyBuilder { HtmlBody = message.HtmlBody, TextBody = message.TextBody }.ToMessageBody();

        if (string.IsNullOrWhiteSpace(settings.Smtp.Host))
        {
            var directory = Path.IsPathRooted(settings.PickupDirectory)
                ? settings.PickupDirectory
                : Path.Combine(environment.ContentRootPath, settings.PickupDirectory);
            Directory.CreateDirectory(directory);
            await mime.WriteToAsync(Path.Combine(directory, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{message.Id:N}.eml"), cancellationToken);
            return;
        }

        using var client = new SmtpClient();
        var security = settings.Smtp.Security.Equals("SslOnConnect", StringComparison.OrdinalIgnoreCase)
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;
        await client.ConnectAsync(settings.Smtp.Host, settings.Smtp.Port, security, cancellationToken);
        if (!string.IsNullOrWhiteSpace(settings.Smtp.UserName))
        {
            await client.AuthenticateAsync(settings.Smtp.UserName, settings.Smtp.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}

/// <summary>Procesa el outbox de correo.</summary>
public interface IEmailDispatcher
{
    Task<int> DispatchPendingAsync(CancellationToken cancellationToken = default);
}

public sealed class EmailDispatcher(IEmailRepository repository, IEmailTransport transport, IUnitOfWork unitOfWork, IClock clock, ILogger<EmailDispatcher> logger) : IEmailDispatcher
{
    public async Task<int> DispatchPendingAsync(CancellationToken cancellationToken = default)
    {
        var due = await repository.GetDueAsync(clock.UtcNow, 50, cancellationToken);
        var sent = 0;
        foreach (var message in due)
        {
            try
            {
                await transport.SendAsync(message, cancellationToken);
                message.MarkSent(clock.UtcNow);
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Fallo al enviar el correo {MessageId} (intento {Attempt}).", message.Id, message.Attempts + 1);
                message.MarkFailedAttempt(clock.UtcNow, ex.Message);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return sent;
    }
}

public sealed class EmailDispatcherHostedService(IServiceScopeFactory scopeFactory, IOptions<EmailOptions> options, ILogger<EmailDispatcherHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.DispatcherEnabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, options.Value.DispatchIntervalSeconds)));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IEmailDispatcher>().DispatchPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error en el despachador de correo.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

public sealed class MaintenanceOptions
{
    public const string SectionName = "Maintenance";

    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 60;
}

/// <summary>Ejecuta el mantenimiento periódicamente (vencimientos, avisos y limpieza son idempotentes).</summary>
public sealed class MaintenanceHostedService(IServiceScopeFactory scopeFactory, IOptions<MaintenanceOptions> options, ILogger<MaintenanceHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, options.Value.IntervalMinutes)));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IMaintenanceService>().RunAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error en el mantenimiento programado.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string RootPath { get; set; } = "App_Data/media";
    public string PublicBasePath { get; set; } = "/media";
}

/// <summary>Almacenamiento en disco local con nombres aleatorios y sin rutas controladas por el usuario.</summary>
public sealed class LocalFileStorage(IOptions<StorageOptions> options, IHostEnvironment environment) : IFileStorage
{
    public string RootPath => Path.GetFullPath(Path.IsPathRooted(options.Value.RootPath)
        ? options.Value.RootPath
        : Path.Combine(environment.ContentRootPath, options.Value.RootPath));

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        if (folder.Contains("..", StringComparison.Ordinal) || !extension.StartsWith('.') || extension.Length > 6)
        {
            throw new ArgumentException("Ruta de almacenamiento inválida.");
        }

        var key = $"{folder.Trim('/')}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken);
        return key;
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = Resolve(key);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    public string GetPublicUrl(string key) => $"{options.Value.PublicBasePath.TrimEnd('/')}/{key}";

    private string Resolve(string key)
    {
        var path = Path.GetFullPath(Path.Combine(RootPath, key.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(RootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Ruta de almacenamiento inválida.");
        }

        return path;
    }
}
