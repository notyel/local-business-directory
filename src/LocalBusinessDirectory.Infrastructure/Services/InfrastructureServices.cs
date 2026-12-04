using LocalBusinessDirectory.Application.Common.Validation;
using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Infrastructure.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Implementations;

namespace LocalBusinessDirectory.Infrastructure.Services;

/// <summary>Configuración del envío de correos.</summary>
public sealed class EmailOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Email";

    /// <summary>Carpeta de los .eml cuando no hay servidor SMTP (<c>SmtpSettings:Host</c> vacío).</summary>
    [NotEmptyOrWhitespace]
    public string PickupDirectory { get; set; } = "App_Data/mail";

    /// <summary>Segundos entre envíos.</summary>
    [Range(1, 3600)]
    public int DispatchIntervalSeconds { get; set; } = 10;

    /// <summary>Si el envío automático está activo.</summary>
    public bool DispatcherEnabled { get; set; } = true;

    /// <summary>Correos por lote.</summary>
    [Range(1, 500)]
    public int BatchSize { get; set; } = 50;

    /// <summary>
    /// Guarda también una copia .eml de cada correo enviado por SMTP. Útil en desarrollo: los enlaces apuntan a
    /// localhost y los buzones (Gmail, Outlook) suelen filtrarlos, así que la copia local permite abrirlos igual.
    /// </summary>
    public bool SaveCopyToPickupDirectory { get; set; }
}

/// <summary>
/// Envía por SMTP con la librería de correo (<see cref="IEmailSender"/>) si hay servidor configurado;
/// si no, escribe archivos .eml (desarrollo y pruebas).
/// </summary>
/// <param name="sender">Dependencia <see cref="IEmailSender"/>.</param>
/// <param name="smtp">Opciones <see cref="SmtpSettings"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="environment">Dependencia <see cref="IHostEnvironment"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class MailKitEmailTransport(IEmailSender sender, IOptions<SmtpSettings> smtp, IOptions<EmailOptions> options, IHostEnvironment environment, IClock clock, ILogger<MailKitEmailTransport> logger) : IEmailTransport
{
    private readonly IEmailSender _sender = sender ?? throw new ArgumentNullException(nameof(sender));
    private readonly IOptions<SmtpSettings> _smtp = smtp ?? throw new ArgumentNullException(nameof(smtp));
    private readonly IOptions<EmailOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly IHostEnvironment _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly ILogger<MailKitEmailTransport> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var email = new OutgoingEmail([message.ToAddress], message.Subject, message.HtmlBody, message.TextBody,
            $"{message.Id:N}@{MessageIdDomain(_smtp.Value)}");
        var settings = _options.Value;
        if (_sender.IsConfigured)
        {
            await _sender.SendAsync(email, cancellationToken).ConfigureAwait(false);
            if (!settings.SaveCopyToPickupDirectory)
            {
                return;
            }
        }
        else
        {
            _logger.LogWarning(LogMessages.SmtpSettingsHostEstaVacioElCorreoSeGuardo, message.Id, settings.PickupDirectory);
        }

        var directory = Path.IsPathRooted(settings.PickupDirectory)
            ? settings.PickupDirectory
            : Path.Combine(_environment.ContentRootPath, settings.PickupDirectory);
        Directory.CreateDirectory(directory);
        var mime = SmtpEmailSender.BuildMessage(WithDefaults(_smtp.Value), email);
        await mime.WriteToAsync(Path.Combine(directory, $"{_clock.UtcNow:yyyyMMddHHmmss}-{message.Id:N}.eml"), cancellationToken).ConfigureAwait(false);
    }

    private static SmtpSettings WithDefaults(SmtpSettings s) => string.IsNullOrWhiteSpace(s.FromEmail) && string.IsNullOrWhiteSpace(s.User)
        ? new SmtpSettings { FromEmail = "no-responder@nayuba.local", FromName = s.FromName }
        : s;

    private static string MessageIdDomain(SmtpSettings s)
    {
        var from = string.IsNullOrWhiteSpace(s.FromEmail) ? s.User : s.FromEmail;
        return from.Contains('@') ? from.Split('@').Last() : "nayuba.local";
    }
}

/// <summary>Procesa el outbox de correo.</summary>
public interface IEmailDispatcher
{
    /// <summary>Envía los correos pendientes.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Cantidad de correos enviados.</returns>
    Task<int> DispatchPendingAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Despachador del outbox. Es seguro con varias instancias o ejecuciones simultáneas: cada lote se reserva con
/// <c>FOR UPDATE SKIP LOCKED</c> y un plazo (lease), así que un correo nunca se envía dos veces en paralelo.
/// </summary>
/// <param name="repository">Dependencia <see cref="IEmailRepository"/>.</param>
/// <param name="transport">Dependencia <see cref="IEmailTransport"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class EmailDispatcher(IEmailRepository repository, IEmailTransport transport, IUnitOfWork unitOfWork, IClock clock, IOptions<EmailOptions> options, ILogger<EmailDispatcher> logger) : IEmailDispatcher
{
    private readonly IEmailRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IEmailTransport _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly IOptions<EmailOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly ILogger<EmailDispatcher> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<int> DispatchPendingAsync(CancellationToken cancellationToken = default)
    {
        var due = await _repository.ClaimDueAsync(_clock.UtcNow, Math.Clamp(_options.Value.BatchSize, 1, 500), cancellationToken).ConfigureAwait(false);
        var sent = 0;
        foreach (var message in due)
        {
            using var logScope = _logger.BeginScope(LogMessages.AmbitoCorreo, message.Id);
            try
            {
                await _transport.SendAsync(message, cancellationToken).ConfigureAwait(false);
                message.MarkSent(_clock.UtcNow);
                sent++;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, LogMessages.FalloAlEnviarElCorreoIntento, message.Id, message.Attempts + 1);
                message.MarkFailedAttempt(_clock.UtcNow, ex.Message);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return sent;
    }
}

/// <summary>Envía periódicamente los correos pendientes.</summary>
/// <param name="scopeFactory">Dependencia <see cref="IServiceScopeFactory"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class EmailDispatcherHostedService(IServiceScopeFactory scopeFactory, IOptions<EmailOptions> options, ILogger<EmailDispatcherHostedService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    private readonly IOptions<EmailOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly ILogger<EmailDispatcherHostedService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.DispatcherEnabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _options.Value.DispatchIntervalSeconds)));
        do
        {
            using var logScope = _logger.BeginScope(LogMessages.AmbitoTarea, nameof(EmailDispatcherHostedService));
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IEmailDispatcher>().DispatchPendingAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, LogMessages.ErrorEnElDespachadorDeCorreo);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}

/// <summary>Configuración del mantenimiento periódico.</summary>
public sealed class MaintenanceOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Maintenance";

    /// <summary>Si está activo.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Minutos entre ejecuciones.</summary>
    [Range(1, 10080)]
    public int IntervalMinutes { get; set; } = 60;
}

/// <summary>Ejecuta el mantenimiento periódicamente (vencimientos, avisos y limpieza son idempotentes).</summary>
/// <param name="scopeFactory">Dependencia <see cref="IServiceScopeFactory"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class MaintenanceHostedService(IServiceScopeFactory scopeFactory, IOptions<MaintenanceOptions> options, ILogger<MaintenanceHostedService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    private readonly IOptions<MaintenanceOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly ILogger<MaintenanceHostedService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, _options.Value.IntervalMinutes)));
        do
        {
            using var logScope = _logger.BeginScope(LogMessages.AmbitoTarea, nameof(MaintenanceHostedService));
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IMaintenanceService>().RunAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, LogMessages.ErrorEnElMantenimientoProgramado);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}

/// <summary>Configuración del almacenamiento de archivos.</summary>
public sealed class StorageOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Storage";

    /// <summary>Carpeta raíz.</summary>
    [NotEmptyOrWhitespace]
    public string RootPath { get; set; } = "App_Data/media";

    /// <summary>Ruta pública de los archivos.</summary>
    [NotEmptyOrWhitespace, RegularExpression("^/.+")]
    public string PublicBasePath { get; set; } = "/media";
}

/// <summary>Almacenamiento de archivos en una carpeta del servidor.</summary>
public interface ILocalFileStorage : IFileStorage
{
    /// <summary>Ruta absoluta de la carpeta donde se guardan los archivos.</summary>
    string RootPath { get; }
}

/// <summary>Almacenamiento en disco local con nombres aleatorios y sin rutas controladas por el usuario.</summary>
/// <param name="options">Opciones.</param>
/// <param name="environment">Dependencia <see cref="IHostEnvironment"/>.</param>
public sealed class LocalFileStorage(IOptions<StorageOptions> options, IHostEnvironment environment) : ILocalFileStorage
{
    private readonly IOptions<StorageOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly IHostEnvironment _environment = environment ?? throw new ArgumentNullException(nameof(environment));

    /// <inheritdoc />
    public string RootPath => Path.GetFullPath(Path.IsPathRooted(_options.Value.RootPath)
        ? _options.Value.RootPath
        : Path.Combine(_environment.ContentRootPath, _options.Value.RootPath));

    /// <inheritdoc />
    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        if (folder.Contains("..", StringComparison.Ordinal) || !extension.StartsWith('.') || extension.Length > 6)
        {
            throw new ArgumentException(ErrorMessages.RutaDeAlmacenamientoInvalida);
        }

        var key = $"{folder.Trim('/')}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
        return key;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = Resolve(key);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public string GetPublicUrl(string key) => $"{_options.Value.PublicBasePath.TrimEnd('/')}/{key}";

    private string Resolve(string key)
    {
        var path = Path.GetFullPath(Path.Combine(RootPath, key.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(RootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(ErrorMessages.RutaDeAlmacenamientoInvalida);
        }

        return path;
    }
}
