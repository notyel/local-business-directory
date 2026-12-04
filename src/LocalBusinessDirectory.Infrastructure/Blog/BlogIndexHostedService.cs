using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Infrastructure.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace LocalBusinessDirectory.Infrastructure.Blog;

/// <summary>
/// Mantiene el índice del blog al día sin reiniciar la aplicación: indexa al arrancar, cuando cambia un archivo de la
/// carpeta de contenido (sondeo, porque el hosting compartido no siempre notifica) y cada <see cref="BlogOptions.RescanMinutes"/>
/// como respaldo, lo que además recoge los cambios de precio de los marcadores. Cada pasada solo procesa lo que cambió.
/// </summary>
/// <param name="scopes">Dependencia <see cref="IServiceScopeFactory"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="environment">Dependencia <see cref="IHostEnvironment"/>.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class BlogIndexHostedService(
    IServiceScopeFactory scopes,
    IOptions<BlogOptions> options,
    IHostEnvironment environment,
    ILogger<BlogIndexHostedService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopes = scopes ?? throw new ArgumentNullException(nameof(scopes));
    private readonly IOptions<BlogOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly IHostEnvironment _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    private readonly ILogger<BlogIndexHostedService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Espera tras un cambio para agrupar los archivos de un mismo despliegue en una sola pasada.</summary>
    private static readonly TimeSpan Debounce = TimeSpan.FromSeconds(2);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = _options.Value;
        if (settings.IndexOnStartup)
        {
            await RunAsync(stoppingToken).ConfigureAwait(false);
        }

        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, settings.ContentPath));
        using var provider = settings.WatchForChanges && Directory.Exists(root)
            ? new PhysicalFileProvider(root) { UsePollingFileWatcher = true, UseActivePolling = true }
            : null;
        var rescan = TimeSpan.FromMinutes(Math.Max(1, settings.RescanMinutes));

        while (!stoppingToken.IsCancellationRequested)
        {
            var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = provider is null
                ? null
                : ChangeToken.OnChange(() => provider.Watch("**/*.md"), () => changed.TrySetResult());
            try
            {
                await Task.WhenAny(changed.Task, Task.Delay(rescan, stoppingToken)).WaitAsync(stoppingToken).ConfigureAwait(false);
                if (changed.Task.IsCompleted)
                {
                    await Task.Delay(Debounce, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await RunAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        using var logScope = _logger.BeginScope(LogMessages.AmbitoTarea, nameof(BlogIndexHostedService));
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IBlogIndexer>().SyncAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // Un fallo (p. ej. la base aún no migrada) no debe tumbar la aplicación: se reintenta en la siguiente pasada.
            _logger.LogError(ex, LogMessages.NoSePudoIndexarElBlog);
        }
    }
}
