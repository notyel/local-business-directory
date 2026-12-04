using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Web.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Nombres de las políticas de límite de peticiones.</summary>
public static class RateLimitPolicies
{
    /// <summary>Formularios de acceso.</summary>
    public const string Auth = "auth";

    /// <summary>Registro de eventos.</summary>
    public const string Tracking = "tracking";

    /// <summary>Formularios que guardan datos.</summary>
    public const string Writes = "writes";
}

/// <summary>Proveedores externos registrados (solo los que tienen credenciales configuradas).</summary>
/// <param name="Providers">Proveedores activos.</param>
public sealed record ExternalProviderRegistry(IReadOnlyList<string> Providers)
{
    /// <summary>Indica si el proveedor está activo.</summary>
    /// <param name="provider">Proveedor externo.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool IsEnabled(string provider) => Providers.Contains(provider, StringComparer.Ordinal);
}

/// <summary>Controlador base con utilidades para traducir resultados de servicios.</summary>
public abstract class AppController : Controller
{
    /// <summary>Usuario que ejecuta la petición.</summary>
    protected Actor CurrentActor => HttpContext.ToActor();

    /// <summary>Identificador del usuario actual.</summary>
    protected Guid CurrentUserId => User.GetRequiredUserId();

    /// <summary>Pasa los errores del resultado al formulario.</summary>
    /// <param name="result">Resultado.</param>
    /// <param name="prefix">Prefijo.</param>
    protected void AddErrors(Result result, string? prefix = null)
    {
        foreach (var error in result.Errors)
        {
            var key = string.IsNullOrEmpty(error.Field) ? string.Empty : prefix is null ? error.Field : $"{prefix}.{error.Field}";
            ModelState.AddModelError(key, error.Message);
        }
    }

    /// <summary>Guarda un aviso para la siguiente página.</summary>
    /// <param name="message">Mensaje.</param>
    protected void Flash(string message) => TempData[FlashMessages.Success] = message;

    /// <summary>Guarda un aviso de error para la siguiente página.</summary>
    /// <param name="message">Mensaje.</param>
    protected void FlashError(string message) => TempData[FlashMessages.Error] = message;

    /// <summary>Convierte NotFound/Forbidden en la respuesta HTTP adecuada; null si el resultado es de validación u OK.</summary>
    /// <param name="result">Resultado.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    protected IActionResult? HandleStatus(Result result) => result.Status switch
    {
        ResultStatus.NotFound => NotFound(),
        ResultStatus.Forbidden => Forbid(),
        _ => null
    };

    /// <summary>Redirige solo a direcciones del sitio.</summary>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="fallbackAction">Acción alternativa.</param>
    /// <param name="fallbackController">Controlador alternativo.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    protected IActionResult RedirectToLocal(string? returnUrl, string fallbackAction = "Index", string fallbackController = "Home") =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(fallbackAction, fallbackController, new { area = string.Empty });

    /// <summary>Quita del formulario los errores con un prefijo.</summary>
    /// <param name="modelState">Estado del formulario.</param>
    /// <param name="prefix">Prefijo.</param>
    protected static void ClearPrefixed(ModelStateDictionary modelState, string prefix)
    {
        foreach (var key in modelState.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
        {
            modelState.Remove(key);
        }
    }
}

/// <summary>
/// Red de seguridad para carreras entre peticiones concurrentes que un caso de uso no resolvió por sí mismo
/// (<see cref="ConcurrencyConflictException"/> o <see cref="UniqueConstraintException"/>): en lugar de un error 500,
/// responde 409 a las peticiones fetch y, en formularios, vuelve a la página anterior con un aviso.
/// </summary>
/// <param name="tempDataFactory">Dependencia <see cref="ITempDataDictionaryFactory"/>.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class ConcurrencyConflictFilter(ITempDataDictionaryFactory tempDataFactory, ILogger<ConcurrencyConflictFilter> logger) : IExceptionFilter
{
    private readonly ITempDataDictionaryFactory _tempDataFactory = tempDataFactory ?? throw new ArgumentNullException(nameof(tempDataFactory));
    private readonly ILogger<ConcurrencyConflictFilter> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Mensaje.</summary>
    public const string Message = "Otra operación modificó esta información al mismo tiempo. Revisa los datos e inténtalo de nuevo.";

    /// <inheritdoc />
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not (ConcurrencyConflictException or UniqueConstraintException))
        {
            return;
        }

        _logger.LogWarning(context.Exception, LogMessages.ConflictoDeConcurrenciaEn, context.HttpContext.Request.Method, context.HttpContext.Request.Path);
        var request = context.HttpContext.Request;
        if (request.Headers.XRequestedWith == "fetch" || HttpMethods.IsGet(request.Method))
        {
            context.Result = new ObjectResult(new { error = Message }) { StatusCode = StatusCodes.Status409Conflict };
        }
        else
        {
            _tempDataFactory.GetTempData(context.HttpContext)[FlashMessages.Error] = Message;
            var referer = request.Headers.Referer.ToString();
            var back = Uri.TryCreate(referer, UriKind.Absolute, out var uri) && uri.Host == request.Host.Host ? uri.PathAndQuery : "/";
            context.Result = new LocalRedirectResult(back);
        }

        context.ExceptionHandled = true;
    }
}
