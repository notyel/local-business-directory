using System.Diagnostics;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Solo en desarrollo: mantiene Tailwind en modo <c>--watch</c> mientras corre la app. La recarga en caliente de
/// Visual Studio / <c>dotnet watch</c> no ejecuta el target <c>BuildTailwindCss</c> del .csproj, así que sin esto las
/// clases nuevas de las vistas y los cambios en <c>Styles/</c> no llegaban a <c>wwwroot/css/site.css</c>. Al
/// regenerarse ese archivo, la recarga del navegador lo detecta y actualiza los estilos sin recargar la página.
/// </summary>
public sealed class TailwindWatchService(IWebHostEnvironment environment, ILogger<TailwindWatchService> logger) : IHostedService
{
    private Process? process;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var root = environment.ContentRootPath;
        if (!Directory.Exists(Path.Combine(root, "node_modules")))
        {
            logger.LogWarning("Tailwind no se vigila: falta node_modules (ejecuta 'npm install' en {Root}).", root);
            return Task.CompletedTask;
        }

        var startInfo = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", "/c npm run watch:css")
            : new ProcessStartInfo("npm", "run watch:css");
        startInfo.WorkingDirectory = root;
        startInfo.UseShellExecute = false;
        startInfo.CreateNoWindow = true;
        // Tailwind v4 termina el modo watch cuando se cierra su stdin: si la app muere sin pasar por StopAsync,
        // el proceso hijo no queda huérfano.
        startInfo.RedirectStandardInput = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;

        try
        {
            process = Process.Start(startInfo);
            if (process is null)
            {
                return Task.CompletedTask;
            }

            process.OutputDataReceived += (_, e) => Log(e.Data);
            process.ErrorDataReceived += (_, e) => Log(e.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            logger.LogInformation("Tailwind en modo watch (Styles/app.css y Styles/features → wwwroot/css).");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo iniciar 'npm run watch:css'.");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Error al detener Tailwind.");
        }
        finally
        {
            process?.Dispose();
            process = null;
        }

        return Task.CompletedTask;
    }

    private void Log(string? line)
    {
        if (!string.IsNullOrWhiteSpace(line))
        {
            logger.LogInformation("[tailwind] {Line}", line.Trim());
        }
    }
}
