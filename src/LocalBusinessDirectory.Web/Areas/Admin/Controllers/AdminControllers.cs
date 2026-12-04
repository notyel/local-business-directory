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
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LocalBusinessDirectory.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public abstract class AdminController : AppController
{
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

    protected IActionResult BackTo(string? returnUrl, string fallbackAction) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(fallbackAction);
}

[Route("admin")]
public sealed class DashboardController(IAdminDashboardService dashboard, IAnalyticsService analytics) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery(Name = "dias")] int days, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Panel de administración";
        ViewData["Stats"] = await analytics.GetGlobalStatsAsync(days, cancellationToken);
        return View(await dashboard.GetAsync(cancellationToken));
    }
}

[Route("admin/usuarios")]
public sealed class UsersController(IAdminUserService users) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, UserStatus? estado, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Usuarios";
        return View(await users.SearchAsync(q, estado, pagina, cancellationToken));
    }

    [HttpPost("{id:guid}/bloquear")]
    public async Task<IActionResult> Block(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await users.BlockAsync(CurrentActor, id, cancellationToken);
        ReportOutcome(result, "Usuario bloqueado y sesiones cerradas.");
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpPost("{id:guid}/desbloquear")]
    public async Task<IActionResult> Unblock(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await users.UnblockAsync(CurrentActor, id, cancellationToken);
        ReportOutcome(result, "Usuario desbloqueado.");
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpPost("{id:guid}/admin")]
    public async Task<IActionResult> SetAdmin(Guid id, bool isAdmin, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await users.SetAdminAsync(CurrentActor, id, isAdmin, cancellationToken);
        ReportOutcome(result, isAdmin ? "Rol de administrador otorgado." : "Rol de administrador retirado.");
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

[Route("admin/negocios")]
public sealed class BusinessesController(IModerationService moderation) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(BusinessStatus? estado, string? q, bool? verificado, string? tipo, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = tipo == "lugar" ? "Lugares de interés" : "Negocios y lugares";
        var kind = tipo switch { "lugar" => ListingKind.Place, "negocio" => ListingKind.Business, _ => (ListingKind?)null };
        return View(await moderation.SearchBusinessesAsync(estado, q, verificado, pagina, cancellationToken, kind));
    }

    [HttpPost("{id:guid}/suspender")]
    public async Task<IActionResult> Suspend(Guid id, string reason, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await moderation.SuspendBusinessAsync(CurrentActor, id, reason, cancellationToken);
        Report(result, "Negocio suspendido.");
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpPost("{id:guid}/aprobar")]
    public async Task<IActionResult> Approve(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await moderation.ApproveBusinessAsync(CurrentActor, id, cancellationToken);
        Report(result, "Negocio publicado.");
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpPost("{id:guid}/verificacion")]
    public async Task<IActionResult> Verify(Guid id, bool verified, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await moderation.SetVerifiedAsync(CurrentActor, id, verified, cancellationToken);
        Report(result, verified ? "Insignia de verificado otorgada." : "Insignia de verificado retirada.");
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpPost("{id:guid}/eliminar")]
    public async Task<IActionResult> Delete(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await moderation.DeleteBusinessAsync(CurrentActor, id, cancellationToken);
        Report(result, "Negocio eliminado.");
        return BackTo(returnUrl, nameof(Index));
    }

    private void Report(Result result, string success)
    {
        if (result.Succeeded) { Flash(success); } else { FlashError(result.FirstError); }
    }
}

[Route("admin/resenas")]
public sealed class ReviewsController(IModerationService moderation) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(ReviewStatus? estado, string? q, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reseñas";
        return View(await moderation.SearchReviewsAsync(estado, q, pagina, cancellationToken));
    }

    [HttpPost("{id:guid}/visibilidad")]
    public async Task<IActionResult> Visibility(Guid id, bool hidden, string? note, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await moderation.SetReviewHiddenAsync(CurrentActor, id, hidden, note, cancellationToken);
        if (result.Succeeded) { Flash(hidden ? "Reseña ocultada." : "Reseña restaurada."); } else { FlashError(result.FirstError); }
        return BackTo(returnUrl, nameof(Index));
    }
}

[Route("admin/reportes")]
public sealed class ReportsController(IModerationService moderation) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(ReportStatus? estado, ReportTargetType? tipo, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reportes";
        ViewData["Status"] = estado ?? ReportStatus.Open;
        return View(await moderation.SearchReportsAsync(estado ?? ReportStatus.Open, tipo, pagina, cancellationToken));
    }

    [HttpPost("{id:guid}/resolver")]
    public async Task<IActionResult> Resolve(Guid id, bool dismissed, string? note, CancellationToken cancellationToken) =>
        AfterAction(await moderation.ResolveReportAsync(CurrentActor, id, dismissed, note, cancellationToken), dismissed ? "Reporte descartado." : "Reporte resuelto.", nameof(Index));
}

[Route("admin/reclamaciones")]
public sealed class ClaimsController(IOwnershipClaimService claims) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(ClaimStatus? estado, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reclamaciones de propiedad";
        ViewData["Status"] = estado ?? ClaimStatus.Pending;
        return View(await claims.SearchAsync(estado ?? ClaimStatus.Pending, pagina, cancellationToken));
    }

    [HttpPost("{id:guid}/resolver")]
    public async Task<IActionResult> Resolve(Guid id, bool approve, string? note, CancellationToken cancellationToken) =>
        AfterAction(await claims.ResolveAsync(CurrentActor, id, approve, note, cancellationToken), approve ? "Reclamación aprobada: la propiedad fue transferida." : "Reclamación rechazada.", nameof(Index));
}

[Route("admin/categorias")]
public sealed class CategoriesController(ICategoryService categories) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Categorías";
        return View(await categories.GetAllForAdminAsync(cancellationToken));
    }

    [HttpGet("nueva")]
    public async Task<IActionResult> Create(int? parentId, CancellationToken cancellationToken) =>
        await FormAsync(new CategoryInput { ParentId = parentId }, null, cancellationToken);

    [HttpPost("nueva")]
    public async Task<IActionResult> Create(CategoryInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await categories.CreateAsync(CurrentActor, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash("Categoría creada.");
                return RedirectToAction(nameof(Index));
            }

            AddErrors(result);
        }

        return await FormAsync(input, null, cancellationToken);
    }

    [HttpGet("{id:int}/editar")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var input = await categories.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : await FormAsync(input, id, cancellationToken);
    }

    [HttpPost("{id:int}/editar")]
    public async Task<IActionResult> Edit(int id, CategoryInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await categories.UpdateAsync(CurrentActor, id, input, cancellationToken);
            if (result.Status == ResultStatus.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                Flash("Categoría actualizada.");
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
        ViewData["Parents"] = (await categories.GetAllForAdminAsync(cancellationToken)).Where(c => c.Id != id).ToList();
        return View("Form", input);
    }
}

[Route("admin/facturacion")]
public sealed class BillingController(IBillingService billing, IPlanAdminService plans) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(OrderStatus? estado, OrderKind? tipo, string? q, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Órdenes de cobro";
        return View(await billing.SearchOrdersAsync(estado, tipo, q, pagina, cancellationToken));
    }

    [HttpPost("ordenes/{id:guid}/confirmar")]
    public async Task<IActionResult> Confirm(Guid id, ConfirmPaymentInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await billing.ConfirmPaymentAsync(CurrentActor, id, input, cancellationToken);
        if (result.Succeeded) { Flash("Pago confirmado y servicio activado."); } else { FlashError(result.FirstError); }
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpPost("ordenes/{id:guid}/anular")]
    public async Task<IActionResult> Cancel(Guid id, string? reason, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await billing.CancelOrderAsync(CurrentActor, id, reason, cancellationToken);
        if (result.Succeeded) { Flash("Orden anulada."); } else { FlashError(result.FirstError); }
        return BackTo(returnUrl, nameof(Index));
    }

    [HttpGet("planes")]
    public async Task<IActionResult> Plans(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Planes y ofertas";
        ViewData["Offers"] = await plans.ListOffersAsync(cancellationToken);
        return View(await plans.ListPlansAsync(cancellationToken));
    }

    [HttpGet("planes/nuevo")]
    public IActionResult CreatePlan() => PlanForm(new PlanInput(), null);

    [HttpGet("planes/{id:int}")]
    public async Task<IActionResult> EditPlan(int id, CancellationToken cancellationToken)
    {
        var input = await plans.GetPlanAsync(id, cancellationToken);
        return input is null ? NotFound() : PlanForm(input, id);
    }

    [HttpPost("planes/nuevo")]
    public Task<IActionResult> CreatePlan(PlanInput input, CancellationToken cancellationToken) => SavePlan(null, input, cancellationToken);

    [HttpPost("planes/{id:int}")]
    public Task<IActionResult> EditPlan(int id, PlanInput input, CancellationToken cancellationToken) => SavePlan(id, input, cancellationToken);

    [HttpGet("ofertas/nueva")]
    public IActionResult CreateOffer() => OfferForm(new FeaturedOfferInput(), null);

    [HttpGet("ofertas/{id:int}")]
    public async Task<IActionResult> EditOffer(int id, CancellationToken cancellationToken)
    {
        var input = await plans.GetOfferAsync(id, cancellationToken);
        return input is null ? NotFound() : OfferForm(input, id);
    }

    [HttpPost("ofertas/nueva")]
    public Task<IActionResult> CreateOffer(FeaturedOfferInput input, CancellationToken cancellationToken) => SaveOffer(null, input, cancellationToken);

    [HttpPost("ofertas/{id:int}")]
    public Task<IActionResult> EditOffer(int id, FeaturedOfferInput input, CancellationToken cancellationToken) => SaveOffer(id, input, cancellationToken);

    private async Task<IActionResult> SavePlan(int? id, PlanInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await plans.SavePlanAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash("Plan guardado.");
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
            var result = await plans.SaveOfferAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash("Oferta guardada.");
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

[Route("admin/anuncios")]
public sealed class AdsController(IAdvertisingService ads, IGeographyService geography, ICategoryService categories) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Publicidad";
        return View(await ads.ListAsync(cancellationToken));
    }

    [HttpGet("nuevo")]
    public Task<IActionResult> Create(CancellationToken cancellationToken) =>
        FormAsync(new AdCampaignInput { StartsOn = DateOnly.FromDateTime(DateTime.UtcNow), EndsOn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)) }, null, cancellationToken);

    [HttpPost("nuevo")]
    public Task<IActionResult> Create(AdCampaignInput input, CancellationToken cancellationToken) => SaveAsync(null, input, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var input = await ads.GetForEditAsync(id, cancellationToken);
        return input is null ? NotFound() : await FormAsync(input, id, cancellationToken);
    }

    [HttpPost("{id:guid}")]
    public Task<IActionResult> Edit(Guid id, AdCampaignInput input, CancellationToken cancellationToken) => SaveAsync(id, input, cancellationToken);

    [HttpPost("{id:guid}/imagen")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Image(Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            FlashError("Selecciona una imagen.");
            return RedirectToAction(nameof(Edit), new { id });
        }

        await using var stream = file.OpenReadStream();
        return AfterAction(await ads.UploadImageAsync(CurrentActor, id, new ImageUpload(stream, file.Length, null), cancellationToken), "Imagen actualizada.", nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/estado")]
    public async Task<IActionResult> Status(Guid id, AdStatus status, CancellationToken cancellationToken) =>
        AfterAction(await ads.SetStatusAsync(CurrentActor, id, status, cancellationToken), "Estado de la campaña actualizado.", nameof(Index));

    private async Task<IActionResult> SaveAsync(Guid? id, AdCampaignInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await ads.SaveAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash("Campaña guardada. Actívala cuando esté lista (y su orden, si tiene, esté pagada).");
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
        ViewData["Departments"] = await geography.GetDepartmentsAsync(cancellationToken);
        ViewData["Categories"] = await categories.GetActiveTreeAsync(cancellationToken);
        ViewData["Campaign"] = id is null ? null : (await ads.ListAsync(cancellationToken)).FirstOrDefault(a => a.Id == id);
        return View("Form", input);
    }
}

[Route("admin/auditoria")]
public sealed class AuditController(IAuditService audit) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? accion, string? entidad, string? id, int pagina, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Auditoría";
        return View(await audit.SearchAsync(accion, entidad, id, pagina, cancellationToken));
    }
}

/// <summary>Estado del índice del blog y reindexación manual (p. ej. tras subir artículos con el vigilante apagado).</summary>
[Route("admin/blog")]
public sealed class BlogAdminController(
    LocalBusinessDirectory.Application.Content.IBlogService blog,
    LocalBusinessDirectory.Application.Content.IBlogIndexer indexer,
    LocalBusinessDirectory.Application.Content.IBlogIndexStatus status,
    IAuditService audit,
    IUnitOfWork unitOfWork) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Blog";
        ViewData["Last"] = status.Last;
        return View(await blog.GetStatsAsync(cancellationToken));
    }

    [HttpPost("reindexar")]
    public async Task<IActionResult> Reindex(bool completo, CancellationToken cancellationToken)
    {
        var report = await indexer.SyncAsync(force: completo, cancellationToken);
        audit.Record(CurrentActor, "blog.reindex", "Blog", null, new { completo, report.Added, report.Updated, report.Removed, Errors = report.Errors.Count });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (report.Skipped)
        {
            FlashError("Otra indexación está en curso. Intenta de nuevo en unos segundos.");
        }
        else if (report.Errors.Count > 0)
        {
            FlashError($"Indexación terminada con {report.Errors.Count} archivo(s) con errores. Revisa el detalle.");
        }
        else
        {
            Flash($"Blog indexado: {report.Added} nuevos, {report.Updated} actualizados, {report.Removed} eliminados, {report.Unchanged} sin cambios.");
        }

        return RedirectToAction(nameof(Index));
    }
}
