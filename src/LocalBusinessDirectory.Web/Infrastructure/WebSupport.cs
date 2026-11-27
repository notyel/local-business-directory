using LocalBusinessDirectory.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LocalBusinessDirectory.Web.Infrastructure;

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Tracking = "tracking";
    public const string Writes = "writes";
}

/// <summary>Proveedores externos registrados (solo los que tienen credenciales configuradas).</summary>
public sealed record ExternalProviderRegistry(IReadOnlyList<string> Providers)
{
    public bool IsEnabled(string provider) => Providers.Contains(provider, StringComparer.Ordinal);
}

/// <summary>Controlador base con utilidades para traducir resultados de servicios.</summary>
public abstract class AppController : Controller
{
    protected Actor CurrentActor => HttpContext.ToActor();

    protected Guid CurrentUserId => User.GetRequiredUserId();

    protected void AddErrors(Result result, string? prefix = null)
    {
        foreach (var error in result.Errors)
        {
            var key = string.IsNullOrEmpty(error.Field) ? string.Empty : prefix is null ? error.Field : $"{prefix}.{error.Field}";
            ModelState.AddModelError(key, error.Message);
        }
    }

    protected void Flash(string message) => TempData[FlashMessages.Success] = message;

    protected void FlashError(string message) => TempData[FlashMessages.Error] = message;

    /// <summary>Convierte NotFound/Forbidden en la respuesta HTTP adecuada; null si el resultado es de validación u OK.</summary>
    protected IActionResult? HandleStatus(Result result) => result.Status switch
    {
        ResultStatus.NotFound => NotFound(),
        ResultStatus.Forbidden => Forbid(),
        _ => null
    };

    protected IActionResult RedirectToLocal(string? returnUrl, string fallbackAction = "Index", string fallbackController = "Home") =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(fallbackAction, fallbackController, new { area = string.Empty });

    protected static void ClearPrefixed(ModelStateDictionary modelState, string prefix)
    {
        foreach (var key in modelState.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
        {
            modelState.Remove(key);
        }
    }
}
