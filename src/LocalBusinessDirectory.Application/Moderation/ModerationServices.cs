using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Moderation;

public sealed class ReportInput
{
    [Required(ErrorMessage = "Selecciona un motivo.")]
    [Display(Name = "Motivo")]
    public ReportReason? Reason { get; set; }

    [StringLength(1000, ErrorMessage = "El detalle no puede superar 1.000 caracteres.")]
    [Display(Name = "Detalle")]
    public string? Details { get; set; }
}

public sealed record ReportRow(
    Guid Id, ReportTargetType TargetType, ReportReason Reason, string? Details, ReportStatus Status, DateTime CreatedAt, string ReporterEmail,
    Guid? BusinessId, string? BusinessName, string? BusinessSlug, BusinessStatus? BusinessStatus,
    Guid? ReviewId, string? ReviewComment, int? ReviewRating, ReviewStatus? ReviewStatus, string? ResolutionNote, DateTime? ResolvedAt);

public sealed record AdminBusinessRow(Guid Id, string Name, string Slug, BusinessStatus Status, string? StatusReason, bool IsVerified, string MunicipalityName, string? OwnerEmail, DateTime CreatedAt, int OpenReports, ListingKind Kind = ListingKind.Business)
{
    public string Url => Business.PublicPath(Kind, Slug);
}

public interface IReportRepository : IRepository<Report>
{
    Task<Report?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasOpenReportAsync(Guid reporterId, Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default);
    Task<PagedResult<ReportRow>> SearchAsync(ReportStatus? status, ReportTargetType? targetType, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Report>> ListOpenForTargetAsync(Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default);
}

public interface IAdminBusinessRepository
{
    Task<PagedResult<AdminBusinessRow>> SearchAsync(BusinessStatus? status, string? query, bool? verified, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null);
}

public interface IReportService
{
    Task<Result> ReportBusinessAsync(Actor actor, Guid businessId, ReportInput input, CancellationToken cancellationToken = default);
    Task<Result> ReportReviewAsync(Actor actor, Guid reviewId, ReportInput input, CancellationToken cancellationToken = default);
}

public sealed class ReportService(
    IReportRepository reports,
    IBusinessRepository businesses,
    IReviewRepository reviews,
    IUnitOfWork unitOfWork,
    IClock clock) : IReportService
{
    public async Task<Result> ReportBusinessAsync(Actor actor, Guid businessId, ReportInput input, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || business.Status != BusinessStatus.Published)
        {
            return Result.NotFound();
        }

        if (business.IsOwnedBy(actor.UserId))
        {
            return Result.Invalid("No puedes reportar tu propio negocio.");
        }

        var validation = Validate(input, Report.BusinessReasons);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (await reports.HasOpenReportAsync(actor.UserId, businessId, null, cancellationToken))
        {
            return Result.Invalid("Ya tienes un reporte abierto sobre este negocio. Lo revisaremos pronto.");
        }

        reports.Add(new Report
        {
            TargetType = ReportTargetType.Business,
            BusinessId = businessId,
            ReporterId = actor.UserId,
            Reason = input.Reason!.Value,
            Details = Clean(input.Details),
            CreatedAt = clock.UtcNow
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ReportReviewAsync(Actor actor, Guid reviewId, ReportInput input, CancellationToken cancellationToken = default)
    {
        var review = await reviews.FindAsync(reviewId, cancellationToken);
        if (review is null || review.Status != ReviewStatus.Published)
        {
            return Result.NotFound();
        }

        if (review.UserId == actor.UserId)
        {
            return Result.Invalid("No puedes reportar tu propia reseña.");
        }

        var validation = Validate(input, Report.ReviewReasons);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (await reports.HasOpenReportAsync(actor.UserId, null, reviewId, cancellationToken))
        {
            return Result.Invalid("Ya tienes un reporte abierto sobre esta reseña.");
        }

        reports.Add(new Report
        {
            TargetType = ReportTargetType.Review,
            ReviewId = reviewId,
            BusinessId = review.BusinessId,
            ReporterId = actor.UserId,
            Reason = input.Reason!.Value,
            Details = Clean(input.Details),
            CreatedAt = clock.UtcNow
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static Result Validate(ReportInput input, IReadOnlyList<ReportReason> allowed)
    {
        if (input.Reason is null || !allowed.Contains(input.Reason.Value))
        {
            return Result.Invalid("Selecciona un motivo válido.", nameof(ReportInput.Reason));
        }

        if (input.Details?.Length > 1000)
        {
            return Result.Invalid("El detalle no puede superar 1.000 caracteres.", nameof(ReportInput.Details));
        }

        if (input.Reason == ReportReason.Other && string.IsNullOrWhiteSpace(input.Details))
        {
            return Result.Invalid("Describe el motivo del reporte.", nameof(ReportInput.Details));
        }

        return Result.Success();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public interface IModerationService
{
    Task<PagedResult<ReportRow>> SearchReportsAsync(ReportStatus? status, ReportTargetType? targetType, int page, CancellationToken cancellationToken = default);
    Task<Result> ResolveReportAsync(Actor actor, Guid reportId, bool dismissed, string? note, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminBusinessRow>> SearchBusinessesAsync(BusinessStatus? status, string? query, bool? verified, int page, CancellationToken cancellationToken = default, ListingKind? kind = null);
    Task<Result> SuspendBusinessAsync(Actor actor, Guid businessId, string reason, CancellationToken cancellationToken = default);
    Task<Result> ApproveBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<Result> SetVerifiedAsync(Actor actor, Guid businessId, bool verified, CancellationToken cancellationToken = default);
    Task<Result> DeleteBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminReviewRow>> SearchReviewsAsync(ReviewStatus? status, string? query, int page, CancellationToken cancellationToken = default);
    Task<Result> SetReviewHiddenAsync(Actor actor, Guid reviewId, bool hidden, string? note, CancellationToken cancellationToken = default);
}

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
    public Task<PagedResult<ReportRow>> SearchReportsAsync(ReportStatus? status, ReportTargetType? targetType, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return reports.SearchAsync(status, targetType, p, size, cancellationToken);
    }

    public async Task<Result> ResolveReportAsync(Actor actor, Guid reportId, bool dismissed, string? note, CancellationToken cancellationToken = default)
    {
        var report = await reports.FindAsync(reportId, cancellationToken);
        if (report is null)
        {
            return Result.NotFound();
        }

        if (report.Status != ReportStatus.Open)
        {
            return Result.Invalid("El reporte ya fue atendido.");
        }

        Close(report, actor, dismissed ? ReportStatus.Dismissed : ReportStatus.Resolved, note);
        audit.Record(actor, dismissed ? "report.dismiss" : "report.resolve", "Report", report.Id, new { note });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public Task<PagedResult<AdminBusinessRow>> SearchBusinessesAsync(BusinessStatus? status, string? query, bool? verified, int page, CancellationToken cancellationToken = default, ListingKind? kind = null)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return adminBusinesses.SearchAsync(status, query?.Trim(), verified, p, size, cancellationToken, kind);
    }

    public async Task<Result> SuspendBusinessAsync(Actor actor, Guid businessId, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            return Result.Invalid("Indica el motivo de la suspensión.", "Reason");
        }

        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null)
        {
            return Result.NotFound();
        }

        business.Status = BusinessStatus.Suspended;
        business.StatusReason = reason.Trim();
        await CloseTargetReportsAsync(actor, businessId, null, "Negocio suspendido.", cancellationToken);
        await NotifyOwnerAsync(business, owner => EmailTemplates.BusinessSuspended(owner.DisplayName, business.Name, business.StatusReason), cancellationToken);
        audit.Record(actor, "business.suspend", "Business", businessId, new { reason });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ApproveBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null)
        {
            return Result.NotFound();
        }

        if (business.Status == BusinessStatus.Published)
        {
            return Result.Invalid("El negocio ya está publicado.");
        }

        if (business.OwnerId is null)
        {
            return Result.Invalid("El negocio no tiene propietario; debe reclamarse antes de publicarse.");
        }

        business.Publish(clock.UtcNow);
        await NotifyOwnerAsync(business, owner => EmailTemplates.BusinessApproved(owner.DisplayName, business.Name, urls.BusinessPage(business.Slug)), cancellationToken);
        audit.Record(actor, "business.approve", "Business", businessId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> SetVerifiedAsync(Actor actor, Guid businessId, bool verified, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null)
        {
            return Result.NotFound();
        }

        business.IsVerified = verified;
        business.VerifiedAt = verified ? clock.UtcNow : null;
        audit.Record(actor, verified ? "business.verify" : "business.unverify", "Business", businessId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteBusinessAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null)
        {
            return Result.NotFound();
        }

        business.IsDeleted = true;
        business.DeletedAt = clock.UtcNow;
        business.Status = BusinessStatus.Unpublished;
        business.StatusReason = "Eliminado por un administrador.";
        await CloseTargetReportsAsync(actor, businessId, null, "Negocio eliminado.", cancellationToken);
        audit.Record(actor, "business.delete", "Business", businessId, new { business.Name });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public Task<PagedResult<AdminReviewRow>> SearchReviewsAsync(ReviewStatus? status, string? query, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return reviews.SearchAsync(status, query?.Trim(), p, size, cancellationToken);
    }

    public async Task<Result> SetReviewHiddenAsync(Actor actor, Guid reviewId, bool hidden, string? note, CancellationToken cancellationToken = default)
    {
        var review = await reviews.FindAsync(reviewId, cancellationToken);
        if (review is null)
        {
            return Result.NotFound();
        }

        review.Status = hidden ? ReviewStatus.Hidden : ReviewStatus.Published;
        review.ModerationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (hidden)
        {
            await CloseTargetReportsAsync(actor, null, reviewId, "Reseña ocultada.", cancellationToken);
        }

        audit.Record(actor, hidden ? "review.hide" : "review.restore", "Review", reviewId, new { note });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await businesses.RecalculateRatingAsync(review.BusinessId, cancellationToken);
        return Result.Success();
    }

    private async Task CloseTargetReportsAsync(Actor actor, Guid? businessId, Guid? reviewId, string note, CancellationToken cancellationToken)
    {
        foreach (var report in await reports.ListOpenForTargetAsync(businessId, reviewId, cancellationToken))
        {
            Close(report, actor, ReportStatus.Resolved, note);
        }
    }

    private void Close(Report report, Actor actor, ReportStatus status, string? note)
    {
        report.Status = status;
        report.ResolvedById = actor.UserId;
        report.ResolvedAt = clock.UtcNow;
        report.ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private async Task NotifyOwnerAsync(Business business, Func<User, LocalBusinessDirectory.Mailing.Abstractions.MailRequest> build, CancellationToken cancellationToken)
    {
        if (business.OwnerId is not { } ownerId)
        {
            return;
        }

        var owner = await users.FindByIdAsync(ownerId, cancellationToken);
        if (owner is { Status: UserStatus.Active })
        {
            emailQueue.Enqueue(owner.Email, build(owner));
        }
    }
}
