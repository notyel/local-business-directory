using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LocalBusinessDirectory.Web.Areas.Admin.Controllers;

/// <summary>Base de los controladores del área de administración.</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public abstract class AdminController : AppController
{
    /// <summary>Avisa el resultado y redirige.</summary>
    /// <param name="result">Resultado.</param>
    /// <param name="success">Si terminó bien.</param>
    /// <param name="action">Acción.</param>
    /// <param name="routeValues">Valores de la ruta.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    protected IActionResult AfterAction(Result result, string success, string action, object? routeValues = null)
    {
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            Flash(success);
        }
        else
        {
            FlashError(string.Join(" ", result.Errors.Select(e => e.Message)));
        }

        return RedirectToAction(action, routeValues);
    }

    /// <summary>Redirige a la página anterior si es local.</summary>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="fallbackAction">Acción alternativa.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    protected IActionResult BackTo(string? returnUrl, string fallbackAction) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(fallbackAction);
}

/// <summary>Panel de administración.</summary>
/// <param name="dashboard">Dependencia <see cref="IAdminDashboardService"/>.</param>
/// <param name="analytics">Dependencia <see cref="IAnalyticsService"/>.</param>
[Route("admin")]
public sealed class DashboardController(IAdminDashboardService dashboard, IAnalyticsService analytics) : AdminController
{
    private readonly IAdminDashboardService _dashboard = dashboard ?? throw new ArgumentNullException(nameof(dashboard));
    private readonly IAnalyticsService _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));

    /// <summary>Muestra el panel.</summary>
    /// <param name="days">Días.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery(Name = "dias")] int days, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Panel de administración";
        ViewData["Stats"] = await _analytics.GetGlobalStatsAsync(days, cancellationToken);
        return View(await _dashboard.GetAsync(cancellationToken));
    }
}

/// <summary>Administración de usuarios.</summary>
/// <param name="users">Dependencia <see cref="IAdminUserService"/>.</param>
[Route("admin/usuarios")]
public sealed class UsersController(IAdminUserService users) : AdminController
{
    private readonly IAdminUserService _users = users ?? throw new ArgumentNullException(nameof(users));

    /// <summary>Lista los usuarios.</summary>
    /// <param name="q">Texto buscado.</param>
    /// <param name="estado">Filtro por estado.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, UserStatus? estado, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Usuarios";
        return View(await _users.SearchAsync(q, estado, pagina, cancellationToken));
    }

    /// <summary>Bloquea un usuario.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/bloquear")]
    public async Task<IActionResult> Block(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _users.BlockAsync(CurrentActor, id, cancellationToken);
        ReportOutcome(result, UserMessages.UsuarioBloqueadoYSesionesCerradas);
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Desbloquea un usuario.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/desbloquear")]
    public async Task<IActionResult> Unblock(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _users.UnblockAsync(CurrentActor, id, cancellationToken);
        ReportOutcome(result, UserMessages.UsuarioDesbloqueado);
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Da o quita el rol de administrador.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="isAdmin">Si es administrador.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/admin")]
    public async Task<IActionResult> SetAdmin(Guid id, bool isAdmin, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _users.SetAdminAsync(CurrentActor, id, isAdmin, cancellationToken);
        ReportOutcome(result, isAdmin ? UserMessages.RolDeAdministradorOtorgado : UserMessages.RolDeAdministradorRetirado);
        return BackTo(returnUrl, nameof(Index));
    }

    private void ReportOutcome(Result result, string success)
    {
        if (result.Succeeded)
        {
            Flash(success);
        }
        else
        {
            FlashError(result.FirstError);
        }
    }
}

/// <summary>Fichas de negocios.</summary>
/// <param name="moderation">Dependencia <see cref="IModerationService"/>.</param>
[Route("admin/negocios")]
public sealed class BusinessesController(IModerationService moderation) : AdminController
{
    private readonly IModerationService _moderation = moderation ?? throw new ArgumentNullException(nameof(moderation));

    /// <summary>Lista los negocios.</summary>
    /// <param name="estado">Filtro por estado.</param>
    /// <param name="q">Texto buscado.</param>
    /// <param name="verificado">Filtro por verificación.</param>
    /// <param name="tipo">Filtro por tipo.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(BusinessStatus? estado, string? q, bool? verificado, string? tipo, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = tipo == "lugar" ? "Lugares de interés" : "Negocios y lugares";
        var kind = tipo switch { "lugar" => ListingKind.Place, "negocio" => ListingKind.Business, _ => (ListingKind?)null };
        return View(await _moderation.SearchBusinessesAsync(estado, q, verificado, pagina, cancellationToken, kind));
    }

    /// <summary>Suspende un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="reason">Motivo.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/suspender")]
    public async Task<IActionResult> Suspend(Guid id, string reason, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _moderation.SuspendBusinessAsync(CurrentActor, id, reason, cancellationToken);
        Report(result, "Negocio suspendido.");
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Aprueba un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/aprobar")]
    public async Task<IActionResult> Approve(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _moderation.ApproveBusinessAsync(CurrentActor, id, cancellationToken);
        Report(result, "Negocio publicado.");
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Cambia la verificación de un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="verified">Si está verificado.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/verificacion")]
    public async Task<IActionResult> Verify(Guid id, bool verified, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _moderation.SetVerifiedAsync(CurrentActor, id, verified, cancellationToken);
        Report(result, verified ? "Insignia de verificado otorgada." : "Insignia de verificado retirada.");
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Elimina un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/eliminar")]
    public async Task<IActionResult> Delete(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _moderation.DeleteBusinessAsync(CurrentActor, id, cancellationToken);
        Report(result, "Negocio eliminado.");
        return BackTo(returnUrl, nameof(Index));
    }

    private void Report(Result result, string success)
    {
        if (result.Succeeded) { Flash(success); } else { FlashError(result.FirstError); }
    }
}

/// <summary>Moderación de reseñas.</summary>
/// <param name="moderation">Dependencia <see cref="IModerationService"/>.</param>
[Route("admin/resenas")]
public sealed class ReviewsController(IModerationService moderation) : AdminController
{
    private readonly IModerationService _moderation = moderation ?? throw new ArgumentNullException(nameof(moderation));

    /// <summary>Lista las reseñas.</summary>
    /// <param name="estado">Filtro por estado.</param>
    /// <param name="q">Texto buscado.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(ReviewStatus? estado, string? q, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reseñas";
        return View(await _moderation.SearchReviewsAsync(estado, q, pagina, cancellationToken));
    }

    /// <summary>Oculta o muestra una reseña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="hidden">Si se oculta.</param>
    /// <param name="note">Nota.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/visibilidad")]
    public async Task<IActionResult> Visibility(Guid id, bool hidden, string? note, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _moderation.SetReviewHiddenAsync(CurrentActor, id, hidden, note, cancellationToken);
        if (result.Succeeded) { Flash(hidden ? UserMessages.ResenaOcultada : UserMessages.ResenaRestaurada); } else { FlashError(result.FirstError); }
        return BackTo(returnUrl, nameof(Index));
    }
}

/// <summary>Revisión de reportes.</summary>
/// <param name="moderation">Dependencia <see cref="IModerationService"/>.</param>
[Route("admin/reportes")]
public sealed class ReportsController(IModerationService moderation) : AdminController
{
    private readonly IModerationService _moderation = moderation ?? throw new ArgumentNullException(nameof(moderation));

    /// <summary>Lista los reportes.</summary>
    /// <param name="estado">Filtro por estado.</param>
    /// <param name="tipo">Filtro por tipo.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(ReportStatus? estado, ReportTargetType? tipo, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reportes";
        ViewData["Status"] = estado ?? ReportStatus.Open;
        return View(await _moderation.SearchReportsAsync(estado ?? ReportStatus.Open, tipo, pagina, cancellationToken));
    }

    /// <summary>Resuelve un reporte.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="dismissed">Si se descarta.</param>
    /// <param name="note">Nota.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/resolver")]
    public async Task<IActionResult> Resolve(Guid id, bool dismissed, string? note, CancellationToken cancellationToken) =>
        AfterAction(await _moderation.ResolveReportAsync(CurrentActor, id, dismissed, note, cancellationToken), dismissed ? UserMessages.ReporteDescartado : UserMessages.ReporteResuelto, nameof(Index));
}

/// <summary>Revisión de reclamaciones de propiedad.</summary>
/// <param name="claims">Dependencia <see cref="IOwnershipClaimService"/>.</param>
[Route("admin/reclamaciones")]
public sealed class ClaimsController(IOwnershipClaimService claims) : AdminController
{
    private readonly IOwnershipClaimService _claims = claims ?? throw new ArgumentNullException(nameof(claims));

    /// <summary>Lista las reclamaciones.</summary>
    /// <param name="estado">Filtro por estado.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(ClaimStatus? estado, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reclamaciones de propiedad";
        ViewData["Status"] = estado ?? ClaimStatus.Pending;
        return View(await _claims.SearchAsync(estado ?? ClaimStatus.Pending, pagina, cancellationToken));
    }

    /// <summary>Resuelve una reclamación.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="approve">Si se aprueba.</param>
    /// <param name="note">Nota.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/resolver")]
    public async Task<IActionResult> Resolve(Guid id, bool approve, string? note, CancellationToken cancellationToken) =>
        AfterAction(await _claims.ResolveAsync(CurrentActor, id, approve, note, cancellationToken), approve ? UserMessages.ReclamacionAprobadaLaPropiedadFueTransferida : UserMessages.ReclamacionRechazada, nameof(Index));
}

/// <summary>Administración de categorías.</summary>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
[Route("admin/categorias")]
public sealed class CategoriesController(ICategoryService categories) : AdminController
{
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));

    /// <summary>Lista las categorías.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Categorías";
        return View(await _categories.GetAllForAdminAsync(cancellationToken));
    }

    /// <summary>Crea una categoría.</summary>
    /// <param name="parentId">Identificador de la categoría padre.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("nueva")]
    public async Task<IActionResult> Create(int? parentId, CancellationToken cancellationToken) =>
        await FormAsync(new CategoryInput { ParentId = parentId }, null, cancellationToken);

    /// <summary>Crea una categoría.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("nueva")]
    public async Task<IActionResult> Create(CategoryInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _categories.CreateAsync(CurrentActor, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.CategoriaCreada);
                return RedirectToAction(nameof(Index));
            }

            AddErrors(result);
        }

        return await FormAsync(input, null, cancellationToken);
    }

    /// <summary>Edita una categoría.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:int}/editar")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var input = await _categories.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : await FormAsync(input, id, cancellationToken);
    }

    /// <summary>Edita una categoría.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:int}/editar")]
    public async Task<IActionResult> Edit(int id, CategoryInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _categories.UpdateAsync(CurrentActor, id, input, cancellationToken);
            if (result.Status == ResultStatus.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                Flash(UserMessages.CategoriaActualizada);
                return RedirectToAction(nameof(Index));
            }

            AddErrors(result);
        }

        return await FormAsync(input, id, cancellationToken);
    }

    private async Task<IActionResult> FormAsync(CategoryInput input, int? id, CancellationToken cancellationToken)
    {
        ViewData["Title"] = id is null ? "Nueva categoría" : "Editar categoría";
        ViewData["Id"] = id;
        ViewData["Parents"] = (await _categories.GetAllForAdminAsync(cancellationToken)).Where(c => c.Id != id).ToList();
        return View("Form", input);
    }
}

/// <summary>Órdenes de pago, planes y ofertas.</summary>
/// <param name="billing">Dependencia <see cref="IBillingService"/>.</param>
/// <param name="plans">Dependencia <see cref="IPlanAdminService"/>.</param>
[Route("admin/facturacion")]
public sealed class BillingController(IBillingService billing, IPlanAdminService plans) : AdminController
{
    private readonly IBillingService _billing = billing ?? throw new ArgumentNullException(nameof(billing));
    private readonly IPlanAdminService _plans = plans ?? throw new ArgumentNullException(nameof(plans));

    /// <summary>Lista las órdenes.</summary>
    /// <param name="estado">Filtro por estado.</param>
    /// <param name="tipo">Filtro por tipo.</param>
    /// <param name="q">Texto buscado.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(OrderStatus? estado, OrderKind? tipo, string? q, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Órdenes de cobro";
        return View(await _billing.SearchOrdersAsync(estado, tipo, q, pagina, cancellationToken));
    }

    /// <summary>Confirma el pago de una orden.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("ordenes/{id:guid}/confirmar")]
    public async Task<IActionResult> Confirm(Guid id, ConfirmPaymentInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _billing.ConfirmPaymentAsync(CurrentActor, id, input, cancellationToken);
        if (result.Succeeded) { Flash(UserMessages.PagoConfirmadoYServicioActivado); } else { FlashError(result.FirstError); }
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Anula una orden.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="reason">Motivo.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("ordenes/{id:guid}/anular")]
    public async Task<IActionResult> Cancel(Guid id, string? reason, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _billing.CancelOrderAsync(CurrentActor, id, reason, cancellationToken);
        if (result.Succeeded) { Flash(UserMessages.OrdenAnulada); } else { FlashError(result.FirstError); }
        return BackTo(returnUrl, nameof(Index));
    }

    /// <summary>Lista los planes y las ofertas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("planes")]
    public async Task<IActionResult> Plans(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Planes y ofertas";
        ViewData["Offers"] = await _plans.ListOffersAsync(cancellationToken);
        return View(await _plans.ListPlansAsync(cancellationToken));
    }

    /// <summary>Crea un plan.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("planes/nuevo")]
    public IActionResult CreatePlan() => PlanForm(new PlanInput(), null);

    /// <summary>Edita un plan.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("planes/{id:int}")]
    public async Task<IActionResult> EditPlan(int id, CancellationToken cancellationToken)
    {
        var input = await _plans.GetPlanAsync(id, cancellationToken);
        return input is null ? NotFound() : PlanForm(input, id);
    }

    /// <summary>Crea un plan.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("planes/nuevo")]
    public Task<IActionResult> CreatePlan(PlanInput input, CancellationToken cancellationToken) => SavePlan(null, input, cancellationToken);

    /// <summary>Edita un plan.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("planes/{id:int}")]
    public Task<IActionResult> EditPlan(int id, PlanInput input, CancellationToken cancellationToken) => SavePlan(id, input, cancellationToken);

    /// <summary>Crea una oferta de destacado.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("ofertas/nueva")]
    public IActionResult CreateOffer() => OfferForm(new FeaturedOfferInput(), null);

    /// <summary>Edita una oferta de destacado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("ofertas/{id:int}")]
    public async Task<IActionResult> EditOffer(int id, CancellationToken cancellationToken)
    {
        var input = await _plans.GetOfferAsync(id, cancellationToken);
        return input is null ? NotFound() : OfferForm(input, id);
    }

    /// <summary>Crea una oferta de destacado.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("ofertas/nueva")]
    public Task<IActionResult> CreateOffer(FeaturedOfferInput input, CancellationToken cancellationToken) => SaveOffer(null, input, cancellationToken);

    /// <summary>Edita una oferta de destacado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("ofertas/{id:int}")]
    public Task<IActionResult> EditOffer(int id, FeaturedOfferInput input, CancellationToken cancellationToken) => SaveOffer(id, input, cancellationToken);

    private async Task<IActionResult> SavePlan(int? id, PlanInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _plans.SavePlanAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.PlanGuardado);
                return RedirectToAction(nameof(Plans));
            }

            AddErrors(result);
        }

        return PlanForm(input, id);
    }

    private async Task<IActionResult> SaveOffer(int? id, FeaturedOfferInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _plans.SaveOfferAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.OfertaGuardada);
                return RedirectToAction(nameof(Plans));
            }

            AddErrors(result);
        }

        return OfferForm(input, id);
    }

    private IActionResult PlanForm(PlanInput input, int? id)
    {
        ViewData["Title"] = id is null ? "Nuevo plan" : "Editar plan";
        ViewData["Id"] = id;
        return View("PlanForm", input);
    }

    private IActionResult OfferForm(FeaturedOfferInput input, int? id)
    {
        ViewData["Title"] = id is null ? "Nueva oferta de destacado" : "Editar oferta";
        ViewData["Id"] = id;
        return View("OfferForm", input);
    }
}

/// <summary>Administración de campañas publicitarias.</summary>
/// <param name="ads">Dependencia <see cref="IAdvertisingService"/>.</param>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
[Route("admin/anuncios")]
public sealed class AdsController(IAdvertisingService ads, IGeographyService geography, ICategoryService categories, IClock clock) : AdminController
{
    private readonly IAdvertisingService _ads = ads ?? throw new ArgumentNullException(nameof(ads));
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>Lista las campañas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Publicidad";
        return View(await _ads.ListAsync(cancellationToken));
    }

    /// <summary>Crea una campaña.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("nuevo")]
    public Task<IActionResult> Create(CancellationToken cancellationToken) =>
        FormAsync(new AdCampaignInput { StartsOn = _clock.ColombiaToday(), EndsOn = _clock.ColombiaToday().AddDays(30) }, null, cancellationToken);

    /// <summary>Crea una campaña.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("nuevo")]
    public Task<IActionResult> Create(AdCampaignInput input, CancellationToken cancellationToken) => SaveAsync(null, input, cancellationToken);

    /// <summary>Edita una campaña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await _ads.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : await FormAsync(input, id, cancellationToken);
    }

    /// <summary>Edita una campaña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}")]
    public Task<IActionResult> Edit(Guid id, AdCampaignInput input, CancellationToken cancellationToken) => SaveAsync(id, input, cancellationToken);

    /// <summary>Sube la imagen de una campaña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="file">Archivo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/imagen")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Image(Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            FlashError(ErrorMessages.SeleccionaUnaImagen);
            return RedirectToAction(nameof(Edit), new { id });
        }

        await using var stream = file.OpenReadStream();
        return AfterAction(await _ads.UploadImageAsync(CurrentActor, id, new ImageUpload(stream, file.Length, null), cancellationToken), UserMessages.ImagenActualizada, nameof(Edit), new { id });
    }

    /// <summary>Cambia el estado de una campaña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="status">Estado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/estado")]
    public async Task<IActionResult> Status(Guid id, AdStatus status, CancellationToken cancellationToken) =>
        AfterAction(await _ads.SetStatusAsync(CurrentActor, id, status, cancellationToken), UserMessages.EstadoDeLaCampanaActualizado, nameof(Index));

    private async Task<IActionResult> SaveAsync(Guid? id, AdCampaignInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _ads.SaveAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.CampanaGuardadaActivalaCuandoEsteListaYSu);
                return RedirectToAction(nameof(Edit), new { id = result.Value });
            }

            AddErrors(result);
        }

        return await FormAsync(input, id, cancellationToken);
    }

    private async Task<IActionResult> FormAsync(AdCampaignInput input, Guid? id, CancellationToken cancellationToken)
    {
        ViewData["Title"] = id is null ? "Nueva campaña" : "Editar campaña";
        ViewData["Id"] = id;
        ViewData["Departments"] = await _geography.GetDepartmentsAsync(cancellationToken);
        ViewData["Categories"] = await _categories.GetActiveTreeAsync(cancellationToken);
        ViewData["Campaign"] = id is null ? null : (await _ads.ListAsync(cancellationToken)).FirstOrDefault(a => a.Id == id);
        return View("Form", input);
    }
}

/// <summary>Consulta de la auditoría.</summary>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
[Route("admin/auditoria")]
public sealed class AuditController(IAuditService audit) : AdminController
{
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));

    /// <summary>Lista la auditoría.</summary>
    /// <param name="accion">Filtro por acción.</param>
    /// <param name="entidad">Filtro por entidad.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="pagina">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(string? accion, string? entidad, string? id, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Auditoría";
        return View(await _audit.SearchAsync(accion, entidad, id, pagina, cancellationToken));
    }
}

/// <summary>Estado del índice del blog y reindexación manual (p. ej. tras subir artículos con el vigilante apagado).</summary>
/// <param name="blog">Servicio del blog.</param>
/// <param name="indexer">Dependencia <see cref="LocalBusinessDirectory.Application.Content.IBlogIndexer"/>.</param>
/// <param name="status">Estado.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
[Route("admin/blog")]
public sealed class BlogAdminController(
    LocalBusinessDirectory.Application.Content.IBlogService blog,
    LocalBusinessDirectory.Application.Content.IBlogIndexer indexer,
    LocalBusinessDirectory.Application.Content.IBlogIndexStatus status,
    IAuditService audit,
    IUnitOfWork unitOfWork) : AdminController
{
    private readonly LocalBusinessDirectory.Application.Content.IBlogService _blog = blog ?? throw new ArgumentNullException(nameof(blog));
    private readonly LocalBusinessDirectory.Application.Content.IBlogIndexer _indexer = indexer ?? throw new ArgumentNullException(nameof(indexer));
    private readonly LocalBusinessDirectory.Application.Content.IBlogIndexStatus _status = status ?? throw new ArgumentNullException(nameof(status));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));

    /// <summary>Muestra el estado del blog.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Blog";
        ViewData["Last"] = _status.Last;
        return View(await _blog.GetStatsAsync(cancellationToken));
    }

    /// <summary>Vuelve a indexar el blog.</summary>
    /// <param name="completo">Si se reconstruye todo el índice.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("reindexar")]
    public async Task<IActionResult> Reindex(bool completo, CancellationToken cancellationToken)
    {
        var report = await _indexer.SyncAsync(force: completo, cancellationToken);
        _audit.Record(CurrentActor, "blog.reindex", "Blog", null, new { completo, report.Added, report.Updated, report.Removed, Errors = report.Errors.Count });
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (report.Skipped)
        {
            FlashError(ErrorMessages.OtraIndexacionEstaEnCursoIntentaDeNuevo);
        }
        else if (report.Errors.Count > 0)
        {
            FlashError(ErrorMessages.Format(ErrorMessages.IndexacionTerminadaConArchivoSConErroresRevisa, report.Errors.Count));
        }
        else
        {
            Flash(UserMessages.Format(UserMessages.BlogIndexadoNuevosActualizadosEliminadosSinCambios, report.Added, report.Updated, report.Removed, report.Unchanged));
        }

        return RedirectToAction(nameof(Index));
    }
}
