using LocalBusinessDirectory.Application.Content;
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
public sealed class BlogIndexHostedService(
    IServiceScopeFactory scopes,
    IOptions<BlogOptions> options,
    IHostEnvironment environment,
    ILogger<BlogIndexHostedService> logger) : BackgroundService
{
    /// <summary>Espera tras un cambio para agrupar los archivos de un mismo despliegue en una sola pasada.</summary>
    private static readonly TimeSpan Debounce = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (settings.IndexOnStartup)
        {
            await RunAsync(stoppingToken);
        }

        var root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, settings.ContentPath));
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
                await Task.WhenAny(changed.Task, Task.Delay(rescan, stoppingToken)).WaitAsync(stoppingToken);
                if (changed.Task.IsCompleted)
                {
                    await Task.Delay(Debounce, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await RunAsync(stoppingToken);
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IBlogIndexer>().SyncAsync(cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // Un fallo (p. ej. la base aún no migrada) no debe tumbar la aplicación: se reintenta en la siguiente pasada.
            logger.LogError(ex, "No se pudo indexar el blog.");
        }
    }
}
