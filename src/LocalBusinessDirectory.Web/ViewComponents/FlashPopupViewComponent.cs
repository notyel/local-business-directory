using LocalBusinessDirectory.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalBusinessDirectory.Web.ViewComponents;

/// <summary>
/// Ventana emergente con el resultado de una acción (mensajes <see cref="FlashMessages"/> en TempData).
/// Uso: <c>&lt;vc:flash-popup /&gt;</c>. Vista: <c>Views/Shared/Components/FlashPopup/Default.cshtml</c>;
/// estilos: <c>Styles/components/flash-popup.css</c>; comportamiento: <c>wwwroot/js/features/flash-popup.js</c>.
/// </summary>
public sealed class FlashPopupViewComponent : ViewComponent
{
    /// <summary>Muestra los avisos pendientes.</summary>
    /// <returns>El resultado del componente.</returns>
    public IViewComponentResult Invoke()
    {
        var success = TempData[FlashMessages.Success] as string;
        var error = TempData[FlashMessages.Error] as string;
        if (string.IsNullOrWhiteSpace(success) && string.IsNullOrWhiteSpace(error))
        {
            return Content(string.Empty);
        }

        return View(new FlashPopupModel(
            string.IsNullOrWhiteSpace(success) ? null : success,
            string.IsNullOrWhiteSpace(error) ? null : error));
    }
}

/// <summary>Mensajes a mostrar. Si hay error, la ventana usa el tono de error.</summary>
/// <param name="Success">Clave o indicador de éxito.</param>
/// <param name="Error">Error.</param>
public sealed record FlashPopupModel(string? Success, string? Error)
{
    /// <summary>Si es un aviso de error.</summary>
    public bool IsError => Error is not null;
}
