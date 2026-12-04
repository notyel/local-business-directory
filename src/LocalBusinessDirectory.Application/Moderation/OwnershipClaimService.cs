using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Moderation;

/// <summary>Datos de una reclamación de propiedad.</summary>
public sealed class ClaimInput
{
    /// <summary>Posición.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IndicaTuCargoORelacionConElNegocio))]
    [StringLength(100, MinimumLength = 3, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Entre3Y100Caracteres))]
    [Display(Name = "Cargo o relación con el negocio")]
    public string Position { get; set; } = string.Empty;

    /// <summary>Teléfono de contacto.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaUnTelefonoDeContacto))]
    [StringLength(20)]
    [Display(Name = "Teléfono de contacto")]
    public string ContactPhone { get; set; } = string.Empty;

    /// <summary>Evidencia de la reclamación.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.DescribeLaEvidenciaQueRespaldaTuSolicitud))]
    [StringLength(2000, MinimumLength = 30, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaEvidenciaDebeTenerEntre30Y2))]
    [Display(Name = "Evidencia (NIT, registro mercantil, redes oficiales, etc.)")]
    public string Evidence { get; set; } = string.Empty;
}

/// <summary>Fila del listado de reclamaciones.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="BusinessSlug">Slug del negocio.</param>
/// <param name="CurrentOwnerEmail">Correo del propietario actual.</param>
/// <param name="ClaimantEmail">Correo de quien reclama.</param>
/// <param name="ClaimantName">Nombre de quien reclama.</param>
/// <param name="Position">Posición.</param>
/// <param name="ContactPhone">Teléfono de contacto.</param>
/// <param name="Evidence">Evidencia de la reclamación.</param>
/// <param name="Status">Estado.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="ReviewNote">Nota de la revisión.</param>
public sealed record ClaimRow(Guid Id, Guid BusinessId, string BusinessName, string BusinessSlug, string? CurrentOwnerEmail, string ClaimantEmail, string ClaimantName, string Position, string ContactPhone, string Evidence, ClaimStatus Status, DateTime CreatedAt, string? ReviewNote);

/// <summary>Persistencia de reclamaciones de propiedad.</summary>
public interface IOwnershipClaimRepository : IRepository<OwnershipClaim>
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<OwnershipClaim?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario tiene una reclamación pendiente.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="claimantId">Identificador de quien reclama.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> HasPendingAsync(Guid businessId, Guid claimantId, CancellationToken cancellationToken = default);

    /// <summary>Reclamaciones pendientes de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<OwnershipClaim>> ListPendingForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Busca reclamaciones.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
}

/// <summary>Reclamaciones de propiedad.</summary>
public interface IOwnershipClaimService
{
    /// <summary>Envía una reclamación.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SubmitAsync(Actor actor, Guid businessId, ClaimInput input, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario tiene una reclamación pendiente.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> HasPendingAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Busca reclamaciones.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, CancellationToken cancellationToken = default);

    /// <summary>Aprueba o rechaza una reclamación.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="claimId">Identificador de la reclamación.</param>
    /// <param name="approve">Si se aprueba.</param>
    /// <param name="note">Nota.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ResolveAsync(Actor actor, Guid claimId, bool approve, string? note, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IOwnershipClaimService"/>.</summary>
/// <param name="claims">Dependencia <see cref="IOwnershipClaimRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="urls">Dependencia <see cref="IAppUrls"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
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
    private readonly IOwnershipClaimRepository _claims = claims ?? throw new ArgumentNullException(nameof(claims));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly IAppUrls _urls = urls ?? throw new ArgumentNullException(nameof(urls));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<Result> SubmitAsync(Actor actor, Guid businessId, ClaimInput input, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(actor.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result.Forbidden();
        }

        if (!user.IsEmailVerified)
        {
            return Result.Forbidden(ErrorMessages.DebesVerificarTuCorreoAntesDeReclamarUn);
        }

        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || business.Status == BusinessStatus.Suspended)
        {
            return Result.NotFound();
        }

        if (business.IsPlace)
        {
            return Result.Invalid(ErrorMessages.LosLugaresDeInteresNoTienenPropietarioY);
        }

        if (business.IsOwnedBy(actor.UserId))
        {
            return Result.Invalid(ErrorMessages.YaAdministrasEsteNegocio);
        }

        if (await _claims.HasPendingAsync(businessId, actor.UserId, cancellationToken).ConfigureAwait(false))
        {
            return Result.Invalid(ErrorMessages.YaTienesUnaSolicitudPendienteParaEsteNegocio);
        }

        var errors = new ValidationErrors();
        var position = input.Position?.Trim() ?? string.Empty;
        var evidence = input.Evidence?.Trim() ?? string.Empty;
        errors.AddIf(position.Length is < 3 or > 100, nameof(ClaimInput.Position), ErrorMessages.Entre3Y100Caracteres);
        errors.AddIf(evidence.Length is < 30 or > 2000, nameof(ClaimInput.Evidence), ErrorMessages.LaEvidenciaDebeTenerEntre30Y2);
        if (!ColombianPhone.TryNormalize(input.ContactPhone, out var phone))
        {
            errors.Add(nameof(ClaimInput.ContactPhone), ErrorMessages.NumeroInvalidoUsa10Digitos);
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
            CreatedAt = _clock.UtcNow
        };
        _claims.Add(claim);
        _audit.Record(actor, "claim.submit", "Business", businessId, new { claimId = claim.Id });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public Task<bool> HasPendingAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        _claims.HasPendingAsync(businessId, userId, cancellationToken);

    /// <inheritdoc />
    public Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return _claims.SearchAsync(status, p, size, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result> ResolveAsync(Actor actor, Guid claimId, bool approve, string? note, CancellationToken cancellationToken = default)
    {
        var claim = await _claims.FindAsync(claimId, cancellationToken).ConfigureAwait(false);
        if (claim is null)
        {
            return Result.NotFound();
        }

        if (claim.Status != ClaimStatus.Pending)
        {
            return Result.Invalid(ErrorMessages.LaSolicitudYaFueResuelta);
        }

        if (!approve && string.IsNullOrWhiteSpace(note))
        {
            return Result.Invalid(ErrorMessages.IndicaElMotivoDelRechazo, "Note");
        }

        var business = await _businesses.FindAsync(claim.BusinessId, cancellationToken).ConfigureAwait(false);
        if (business is null)
        {
            return Result.NotFound();
        }

        var now = _clock.UtcNow;
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        claim.Status = approve ? ClaimStatus.Approved : ClaimStatus.Rejected;
        claim.ReviewedAt = now;
        claim.ReviewedById = actor.UserId;
        claim.ReviewNote = trimmedNote;

        var claimant = await _users.FindByIdAsync(claim.ClaimantId, cancellationToken).ConfigureAwait(false);
        if (approve)
        {
            var previousOwnerId = business.OwnerId;
            business.OwnerId = claim.ClaimantId;
            if (business.Status == BusinessStatus.Unpublished && previousOwnerId is null)
            {
                business.Publish(now);
            }

            foreach (var other in await _claims.ListPendingForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false))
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
                var previous = await _users.FindByIdAsync(prevId, cancellationToken).ConfigureAwait(false);
                if (previous is { Status: UserStatus.Active })
                {
                    _emailQueue.Enqueue(previous.Email, EmailTemplates.OwnershipTransferred(previous.DisplayName, business.Name));
                }
            }
        }

        if (claimant is { Status: UserStatus.Active })
        {
            _emailQueue.Enqueue(claimant.Email, EmailTemplates.ClaimResolved(claimant.DisplayName, business.Name, approve, trimmedNote, approve ? _urls.ManageBusiness(business.Id) : _urls.BusinessPage(business.Slug)));
        }

        _audit.Record(actor, approve ? "claim.approve" : "claim.reject", "OwnershipClaim", claim.Id, new { businessId = business.Id, note = trimmedNote });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
