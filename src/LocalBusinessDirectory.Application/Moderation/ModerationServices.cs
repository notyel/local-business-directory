using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Moderation;

/// <summary>Datos de un reporte.</summary>
public sealed class ReportInput
{
    /// <summary>Motivo.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.SeleccionaUnMotivo))]
    [Display(Name = "Motivo")]
    public ReportReason? Reason { get; set; }

    /// <summary>Detalle.</summary>
    [StringLength(1000, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElDetalleNoPuedeSuperar1000Caracteres))]
    [Display(Name = "Detalle")]
    public string? Details { get; set; }
}

/// <summary>Fila del listado de reportes.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="TargetType">Tipo de lo reportado.</param>
/// <param name="Reason">Motivo.</param>
/// <param name="Details">Detalle.</param>
/// <param name="Status">Estado.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="ReporterEmail">Correo de quien reporta.</param>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="BusinessSlug">Slug del negocio.</param>
/// <param name="BusinessStatus">Estado del negocio.</param>
/// <param name="ReviewId">Identificador de la reseña.</param>
/// <param name="ReviewComment">Comentario de la reseña.</param>
/// <param name="ReviewRating">Calificación de la reseña.</param>
/// <param name="ReviewStatus">Estado de la reseña.</param>
/// <param name="ResolutionNote">Nota de la resolución.</param>
/// <param name="ResolvedAt">Momento de la resolución (UTC).</param>
public sealed record ReportRow(
    Guid Id, ReportTargetType TargetType, ReportReason Reason, string? Details, ReportStatus Status, DateTime CreatedAt, string ReporterEmail,
    Guid? BusinessId, string? BusinessName, string? BusinessSlug, BusinessStatus? BusinessStatus,
    Guid? ReviewId, string? ReviewComment, int? ReviewRating, ReviewStatus? ReviewStatus, string? ResolutionNote, DateTime? ResolvedAt);

/// <summary>Fila del listado administrativo de negocios.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Status">Estado.</param>
/// <param name="StatusReason">Motivo del estado.</param>
/// <param name="IsVerified">Si está verificado.</param>
/// <param name="MunicipalityName">Nombre del municipio.</param>
/// <param name="OwnerEmail">Correo del propietario.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="OpenReports">Reportes abiertos.</param>
/// <param name="Kind">Tipo.</param>
public sealed record AdminBusinessRow(Guid Id, string Name, string Slug, BusinessStatus Status, string? StatusReason, bool IsVerified, string MunicipalityName, string? OwnerEmail, DateTime CreatedAt, int OpenReports, ListingKind Kind = ListingKind.Business)
{
    /// <summary>Dirección.</summary>
    public string Url => Business.PublicPath(Kind, Slug);
}

/// <summary>Persistencia de reportes.</summary>
public interface IReportRepository : IRepository<Report>
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Report?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario ya tiene un reporte abierto.</summary>
    /// <param name="reporterId">Identificador de quien reporta.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="reviewId">Identificador de la reseña.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> HasOpenReportAsync(Guid reporterId, Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default);

    /// <summary>Busca reportes.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="targetType">Tipo de lo reportado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<ReportRow>> SearchAsync(ReportStatus? status, ReportTargetType? targetType, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Reportes abiertos sobre un contenido.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="reviewId">Identificador de la reseña.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<Report>> ListOpenForTargetAsync(Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default);
}

/// <summary>Consultas administrativas de negocios.</summary>
public interface IAdminBusinessRepository
{
    /// <summary>Busca negocios.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="verified">Si está verificado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <param name="kind">Tipo.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AdminBusinessRow>> SearchAsync(BusinessStatus? status, string? query, bool? verified, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null);
}

/// <summary>Envío de reportes.</summary>
public interface IReportService
{
    /// <summary>Reporta un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ReportBusinessAsync(Actor actor, Guid businessId, ReportInput input, CancellationToken cancellationToken = default);

    /// <summary>Reporta una reseña.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="reviewId">Identificador de la reseña.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ReportReviewAsync(Actor actor, Guid reviewId, ReportInput input, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IReportService"/>.</summary>
/// <param name="reports">Dependencia <see cref="IReportRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="reviews">Dependencia <see cref="IReviewRepository"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class ReportService(
    IReportRepository reports,
    IBusinessRepository businesses,
    IReviewRepository reviews,
    IUnitOfWork unitOfWork,
    IClock clock) : IReportService
{
    private readonly IReportRepository _reports = reports ?? throw new ArgumentNullException(nameof(reports));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IReviewRepository _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<Result> ReportBusinessAsync(Actor actor, Guid businessId, ReportInput input, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || business.Status != BusinessStatus.Published)
        {
            return Result.NotFound();
        }

        if (business.IsOwnedBy(actor.UserId))
        {
            return Result.Invalid(ErrorMessages.NoPuedesReportarTuPropioNegocio);
        }

        var validation = Validate(input, Report.BusinessReasons);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (await _reports.HasOpenReportAsync(actor.UserId, businessId, null, cancellationToken).ConfigureAwait(false))
        {
            return Result.Invalid(ErrorMessages.YaTienesUnReporteAbiertoSobreEsteNegocio);
        }

        _reports.Add(new Report
        {
            TargetType = ReportTargetType.Business,
            BusinessId = businessId,
            ReporterId = actor.UserId,
            Reason = input.Reason!.Value,
            Details = Clean(input.Details),
            CreatedAt = _clock.UtcNow
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ReportReviewAsync(Actor actor, Guid reviewId, ReportInput input, CancellationToken cancellationToken = default)
    {
        var review = await _reviews.FindAsync(reviewId, cancellationToken).ConfigureAwait(false);
        if (review is null || review.Status != ReviewStatus.Published)
        {
            return Result.NotFound();
        }

        if (review.UserId == actor.UserId)
        {
            return Result.Invalid(ErrorMessages.NoPuedesReportarTuPropiaResena);
        }

        var validation = Validate(input, Report.ReviewReasons);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (await _reports.HasOpenReportAsync(actor.UserId, null, reviewId, cancellationToken).ConfigureAwait(false))
        {
            return Result.Invalid(ErrorMessages.YaTienesUnReporteAbiertoSobreEstaResena);
        }

        _reports.Add(new Report
        {
            TargetType = ReportTargetType.Review,
            ReviewId = reviewId,
            BusinessId = review.BusinessId,
            ReporterId = actor.UserId,
            Reason = input.Reason!.Value,
            Details = Clean(input.Details),
            CreatedAt = _clock.UtcNow
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static Result Validate(ReportInput input, IReadOnlyList<ReportReason> allowed)
    {
        if (input.Reason is null || !allowed.Contains(input.Reason.Value))
        {
            return Result.Invalid(ErrorMessages.SeleccionaUnMotivoValido, nameof(ReportInput.Reason));
        }

        if (input.Details?.Length > 1000)
        {
            return Result.Invalid(ErrorMessages.ElDetalleNoPuedeSuperar1000Caracteres, nameof(ReportInput.Details));
        }

        if (input.Reason == ReportReason.Other && string.IsNullOrWhiteSpace(input.Details))
        {
            return Result.Invalid(ErrorMessages.DescribeElMotivoDelReporte, nameof(ReportInput.Details));
        }

        return Result.Success();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Moderación de negocios, reseñas y reportes.</summary>
public interface IModerationService
{
    /// <summary>Busca reportes.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="targetType">Tipo de lo reportado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<ReportRow>> SearchReportsAsync(ReportStatus? status, ReportTargetType? targetType, int page, CancellationToken cancellationToken = default);

    /// <summary>Resuelve un reporte.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="reportId">Identificador del reporte.</param>
    /// <param name="dismissed">Si se descarta.</param>
    /// <param name="note">Nota.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ResolveReportAsync(Actor actor, Guid reportId, bool dismissed, string? note, CancellationToken cancellationToken = default);

    /// <summary>Busca negocios.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="verified">Si está verificado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <param name="kind">Tipo.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AdminBusinessRow>> SearchBusinessesAsync(BusinessStatus? status, string? query, bool? verified, int page, CancellationToken cancellationToken = default, ListingKind? kind = null);

    /// <summary>Suspende un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="reason">Motivo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SuspendBusinessAsync(Actor actor, Guid businessId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Aprueba un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ApproveBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Cambia la verificación de un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="verified">Si está verificado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SetVerifiedAsync(Actor actor, Guid businessId, bool verified, CancellationToken cancellationToken = default);

    /// <summary>Elimina un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Busca reseñas.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AdminReviewRow>> SearchReviewsAsync(ReviewStatus? status, string? query, int page, CancellationToken cancellationToken = default);

    /// <summary>Oculta o muestra una reseña.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="reviewId">Identificador de la reseña.</param>
    /// <param name="hidden">Si se oculta.</param>
    /// <param name="note">Nota.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SetReviewHiddenAsync(Actor actor, Guid reviewId, bool hidden, string? note, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IModerationService"/>.</summary>
/// <param name="reports">Dependencia <see cref="IReportRepository"/>.</param>
/// <param name="adminBusinesses">Dependencia <see cref="IAdminBusinessRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="reviews">Dependencia <see cref="IReviewRepository"/>.</param>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="urls">Dependencia <see cref="IAppUrls"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class ModerationService(
    IReportRepository reports,
    IAdminBusinessRepository adminBusinesses,
    IBusinessRepository businesses,
    IReviewRepository reviews,
    IUserRepository users,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock) : IModerationService
{
    private readonly IReportRepository _reports = reports ?? throw new ArgumentNullException(nameof(reports));
    private readonly IAdminBusinessRepository _adminBusinesses = adminBusinesses ?? throw new ArgumentNullException(nameof(adminBusinesses));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IReviewRepository _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly IAppUrls _urls = urls ?? throw new ArgumentNullException(nameof(urls));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public Task<PagedResult<ReportRow>> SearchReportsAsync(ReportStatus? status, ReportTargetType? targetType, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return _reports.SearchAsync(status, targetType, p, size, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result> ResolveReportAsync(Actor actor, Guid reportId, bool dismissed, string? note, CancellationToken cancellationToken = default)
    {
        var report = await _reports.FindAsync(reportId, cancellationToken).ConfigureAwait(false);
        if (report is null)
        {
            return Result.NotFound();
        }

        if (report.Status != ReportStatus.Open)
        {
            return Result.Invalid(ErrorMessages.ElReporteYaFueAtendido);
        }

        Close(report, actor, dismissed ? ReportStatus.Dismissed : ReportStatus.Resolved, note);
        _audit.Record(actor, dismissed ? "report.dismiss" : "report.resolve", "Report", report.Id, new { note });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public Task<PagedResult<AdminBusinessRow>> SearchBusinessesAsync(BusinessStatus? status, string? query, bool? verified, int page, CancellationToken cancellationToken = default, ListingKind? kind = null)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return _adminBusinesses.SearchAsync(status, query?.Trim(), verified, p, size, cancellationToken, kind);
    }

    /// <inheritdoc />
    public async Task<Result> SuspendBusinessAsync(Actor actor, Guid businessId, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            return Result.Invalid(ErrorMessages.IndicaElMotivoDeLaSuspension, "Reason");
        }

        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null)
        {
            return Result.NotFound();
        }

        business.Status = BusinessStatus.Suspended;
        business.StatusReason = reason.Trim();
        await CloseTargetReportsAsync(actor, businessId, null, "Negocio suspendido.", cancellationToken).ConfigureAwait(false);
        await NotifyOwnerAsync(business, owner => EmailTemplates.BusinessSuspended(owner.DisplayName, business.Name, business.StatusReason), cancellationToken).ConfigureAwait(false);
        _audit.Record(actor, "business.suspend", "Business", businessId, new { reason });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ApproveBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null)
        {
            return Result.NotFound();
        }

        if (business.Status == BusinessStatus.Published)
        {
            return Result.Invalid(ErrorMessages.ElNegocioYaEstaPublicado);
        }

        if (business.OwnerId is null)
        {
            return Result.Invalid(ErrorMessages.ElNegocioNoTienePropietarioDebeReclamarseAntes);
        }

        business.Publish(_clock.UtcNow);
        await NotifyOwnerAsync(business, owner => EmailTemplates.BusinessApproved(owner.DisplayName, business.Name, _urls.BusinessPage(business.Slug)), cancellationToken).ConfigureAwait(false);
        _audit.Record(actor, "business.approve", "Business", businessId);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> SetVerifiedAsync(Actor actor, Guid businessId, bool verified, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null)
        {
            return Result.NotFound();
        }

        business.IsVerified = verified;
        business.VerifiedAt = verified ? _clock.UtcNow : null;
        _audit.Record(actor, verified ? "business.verify" : "business.unverify", "Business", businessId);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null)
        {
            return Result.NotFound();
        }

        business.IsDeleted = true;
        business.DeletedAt = _clock.UtcNow;
        business.Status = BusinessStatus.Unpublished;
        business.StatusReason = "Eliminado por un administrador.";
        await CloseTargetReportsAsync(actor, businessId, null, "Negocio eliminado.", cancellationToken).ConfigureAwait(false);
        _audit.Record(actor, "business.delete", "Business", businessId, new { business.Name });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public Task<PagedResult<AdminReviewRow>> SearchReviewsAsync(ReviewStatus? status, string? query, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return _reviews.SearchAsync(status, query?.Trim(), p, size, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result> SetReviewHiddenAsync(Actor actor, Guid reviewId, bool hidden, string? note, CancellationToken cancellationToken = default)
    {
        var review = await _reviews.FindAsync(reviewId, cancellationToken).ConfigureAwait(false);
        if (review is null)
        {
            return Result.NotFound();
        }

        review.Status = hidden ? ReviewStatus.Hidden : ReviewStatus.Published;
        review.ModerationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (hidden)
        {
            await CloseTargetReportsAsync(actor, null, reviewId, "Reseña ocultada.", cancellationToken).ConfigureAwait(false);
        }

        _audit.Record(actor, hidden ? "review.hide" : "review.restore", "Review", reviewId, new { note });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _businesses.RecalculateRatingAsync(review.BusinessId, cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task CloseTargetReportsAsync(Actor actor, Guid? businessId, Guid? reviewId, string note, CancellationToken cancellationToken)
    {
        foreach (var report in await _reports.ListOpenForTargetAsync(businessId, reviewId, cancellationToken).ConfigureAwait(false))
        {
            Close(report, actor, ReportStatus.Resolved, note);
        }
    }

    private void Close(Report report, Actor actor, ReportStatus status, string? note)
    {
        report.Status = status;
        report.ResolvedById = actor.UserId;
        report.ResolvedAt = _clock.UtcNow;
        report.ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private async Task NotifyOwnerAsync(Business business, Func<User, LocalBusinessDirectory.Mailing.Abstractions.MailRequest> build, CancellationToken cancellationToken)
    {
        if (business.OwnerId is not { } ownerId)
        {
            return;
        }

        var owner = await _users.FindByIdAsync(ownerId, cancellationToken).ConfigureAwait(false);
        if (owner is { Status: UserStatus.Active })
        {
            _emailQueue.Enqueue(owner.Email, build(owner));
        }
    }
}
