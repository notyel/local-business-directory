using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Moderation;

public sealed class ClaimInput
{
    [Required(ErrorMessage = "Indica tu cargo o relación con el negocio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Entre 3 y 100 caracteres.")]
    [Display(Name = "Cargo o relación con el negocio")]
    public string Position { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa un teléfono de contacto.")]
    [StringLength(20)]
    [Display(Name = "Teléfono de contacto")]
    public string ContactPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe la evidencia que respalda tu solicitud.")]
    [StringLength(2000, MinimumLength = 30, ErrorMessage = "La evidencia debe tener entre 30 y 2.000 caracteres.")]
    [Display(Name = "Evidencia (NIT, registro mercantil, redes oficiales, etc.)")]
    public string Evidence { get; set; } = string.Empty;
}

public sealed record ClaimRow(Guid Id, Guid BusinessId, string BusinessName, string BusinessSlug, string? CurrentOwnerEmail, string ClaimantEmail, string ClaimantName, string Position, string ContactPhone, string Evidence, ClaimStatus Status, DateTime CreatedAt, string? ReviewNote);

public interface IOwnershipClaimRepository : IRepository<OwnershipClaim>
{
    Task<OwnershipClaim?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasPendingAsync(Guid businessId, Guid claimantId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OwnershipClaim>> ListPendingForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
}

public interface IOwnershipClaimService
{
    Task<Result> SubmitAsync(Actor actor, Guid businessId, ClaimInput input, CancellationToken cancellationToken = default);
    Task<bool> HasPendingAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);
    Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, CancellationToken cancellationToken = default);
    Task<Result> ResolveAsync(Actor actor, Guid claimId, bool approve, string? note, CancellationToken cancellationToken = default);
}

public sealed class OwnershipClaimService(
    IOwnershipClaimRepository claims,
    IBusinessRepository businesses,
    IUserRepository users,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock) : IOwnershipClaimService
{
    public async Task<Result> SubmitAsync(Actor actor, Guid businessId, ClaimInput input, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(actor.UserId, cancellationToken);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result.Forbidden();
        }

        if (!user.IsEmailVerified)
        {
            return Result.Forbidden("Debes verificar tu correo antes de reclamar un negocio.");
        }

        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || business.Status == BusinessStatus.Suspended)
        {
            return Result.NotFound();
        }

        if (business.IsPlace)
        {
            return Result.Invalid("Los lugares de interés no tienen propietario y no se pueden reclamar.");
        }

        if (business.IsOwnedBy(actor.UserId))
        {
            return Result.Invalid("Ya administras este negocio.");
        }

        if (await claims.HasPendingAsync(businessId, actor.UserId, cancellationToken))
        {
            return Result.Invalid("Ya tienes una solicitud pendiente para este negocio.");
        }

        var errors = new ValidationErrors();
        var position = input.Position?.Trim() ?? string.Empty;
        var evidence = input.Evidence?.Trim() ?? string.Empty;
        errors.AddIf(position.Length is < 3 or > 100, nameof(ClaimInput.Position), "Entre 3 y 100 caracteres.");
        errors.AddIf(evidence.Length is < 30 or > 2000, nameof(ClaimInput.Evidence), "La evidencia debe tener entre 30 y 2.000 caracteres.");
        if (!ColombianPhone.TryNormalize(input.ContactPhone, out var phone))
        {
            errors.Add(nameof(ClaimInput.ContactPhone), "Número inválido. Usa 10 dígitos.");
        }

        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var claim = new OwnershipClaim
        {
            BusinessId = businessId,
            ClaimantId = actor.UserId,
            Position = position,
            ContactPhone = phone,
            Evidence = evidence,
            CreatedAt = clock.UtcNow
        };
        claims.Add(claim);
        audit.Record(actor, "claim.submit", "Business", businessId, new { claimId = claim.Id });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public Task<bool> HasPendingAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        claims.HasPendingAsync(businessId, userId, cancellationToken);

    public Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return claims.SearchAsync(status, p, size, cancellationToken);
    }

    public async Task<Result> ResolveAsync(Actor actor, Guid claimId, bool approve, string? note, CancellationToken cancellationToken = default)
    {
        var claim = await claims.FindAsync(claimId, cancellationToken);
        if (claim is null)
        {
            return Result.NotFound();
        }

        if (claim.Status != ClaimStatus.Pending)
        {
            return Result.Invalid("La solicitud ya fue resuelta.");
        }

        if (!approve && string.IsNullOrWhiteSpace(note))
        {
            return Result.Invalid("Indica el motivo del rechazo.", "Note");
        }

        var business = await businesses.FindAsync(claim.BusinessId, cancellationToken);
        if (business is null)
        {
            return Result.NotFound();
        }

        var now = clock.UtcNow;
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        claim.Status = approve ? ClaimStatus.Approved : ClaimStatus.Rejected;
        claim.ReviewedAt = now;
        claim.ReviewedById = actor.UserId;
        claim.ReviewNote = trimmedNote;

        var claimant = await users.FindByIdAsync(claim.ClaimantId, cancellationToken);
        if (approve)
        {
            var previousOwnerId = business.OwnerId;
            business.OwnerId = claim.ClaimantId;
            if (business.Status == BusinessStatus.Unpublished && previousOwnerId is null)
            {
                business.Publish(now);
            }

            foreach (var other in await claims.ListPendingForBusinessAsync(business.Id, cancellationToken))
            {
                if (other.Id == claim.Id)
                {
                    continue;
                }

                other.Status = ClaimStatus.Rejected;
                other.ReviewedAt = now;
                other.ReviewedById = actor.UserId;
                other.ReviewNote = "Se aprobó otra solicitud de propiedad para este negocio.";
            }

            if (previousOwnerId is { } prevId && prevId != claim.ClaimantId)
            {
                var previous = await users.FindByIdAsync(prevId, cancellationToken);
                if (previous is { Status: UserStatus.Active })
                {
                    emailQueue.Enqueue(previous.Email, EmailTemplates.OwnershipTransferred(previous.DisplayName, business.Name));
                }
            }
        }

        if (claimant is { Status: UserStatus.Active })
        {
            emailQueue.Enqueue(claimant.Email, EmailTemplates.ClaimResolved(claimant.DisplayName, business.Name, approve, trimmedNote, approve ? urls.ManageBusiness(business.Id) : urls.BusinessPage(business.Slug)));
        }

        audit.Record(actor, approve ? "claim.approve" : "claim.reject", "OwnershipClaim", claim.Id, new { businessId = business.Id, note = trimmedNote });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
