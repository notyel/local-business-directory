using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Engagement;

/// <summary>Orden de las reseñas.</summary>
public enum ReviewSort
{
    /// <summary>Más recientes primero.</summary>
    Newest = 0,

    /// <summary>Mejor calificación primero.</summary>
    Highest = 1,

    /// <summary>Peor calificación primero.</summary>
    Lowest = 2,

    /// <summary>Solo reseñas con fotos, de la más reciente a la más antigua.</summary>
    WithPhotos = 3
}

/// <summary>Datos del formulario de reseña.</summary>
public sealed class ReviewInput
{
    /// <summary>Calificación.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.SeleccionaUnaCalificacion))]
    [Range(Review.MinRating, Review.MaxRating, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaCalificacionDebeEstarEntre1Y5))]
    [Display(Name = "Calificación")]
    public int? Rating { get; set; }

    /// <summary>Comentario.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.EscribeTuComentario))]
    [StringLength(Review.MaxCommentLength, MinimumLength = Review.MinCommentLength, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElComentarioDebeTenerEntre20Y2))]
    [Display(Name = "Comentario")]
    public string Comment { get; set; } = string.Empty;
}

/// <summary>Foto de una reseña para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Url">Dirección.</param>
public sealed record ReviewPhotoDto(Guid Id, string Url);

/// <summary>Reseña para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="UserId">Identificador del usuario.</param>
/// <param name="AuthorName">Nombre del autor.</param>
/// <param name="Rating">Calificación.</param>
/// <param name="Comment">Comentario.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="EditedAt">Momento de la última edición (UTC).</param>
/// <param name="Status">Estado.</param>
public sealed record ReviewDto(Guid Id, Guid UserId, string AuthorName, int Rating, string Comment, DateTime CreatedAt, DateTime? EditedAt, ReviewStatus Status)
{
    /// <summary>Fotos.</summary>
    public IReadOnlyList<ReviewPhotoDto> Photos { get; init; } = [];
}

/// <summary>Reseña del usuario en su panel.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="BusinessSlug">Slug del negocio.</param>
/// <param name="Rating">Calificación.</param>
/// <param name="Comment">Comentario.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="EditedAt">Momento de la última edición (UTC).</param>
/// <param name="Status">Estado.</param>
public sealed record MyReviewDto(Guid Id, Guid BusinessId, string BusinessName, string BusinessSlug, int Rating, string Comment, DateTime CreatedAt, DateTime? EditedAt, ReviewStatus Status)
{
    /// <summary>Fotos.</summary>
    public IReadOnlyList<ReviewPhotoDto> Photos { get; init; } = [];
}

/// <summary>Resumen de calificaciones.</summary>
/// <param name="Average">Promedio.</param>
/// <param name="Count">Cantidad.</param>
/// <param name="Distribution">Reseñas por calificación.</param>
public sealed record ReviewSummaryDto(decimal Average, int Count, IReadOnlyDictionary<int, int> Distribution)
{
    /// <summary>Reseñas publicadas que tienen al menos una foto.</summary>
    public int WithPhotosCount { get; init; }

    /// <summary>Porcentaje de reseñas de 4 o 5 estrellas.</summary>
    public int RecommendPercent => Count == 0
        ? 0
        : (int)Math.Round(100m * (Distribution.GetValueOrDefault(4) + Distribution.GetValueOrDefault(5)) / Count);
}

/// <summary>Foto de un cliente en la galería destacada de la ficha.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="ReviewId">Identificador de la reseña.</param>
/// <param name="Url">Dirección.</param>
/// <param name="AuthorName">Nombre del autor.</param>
/// <param name="Rating">Calificación.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
public sealed record CustomerPhotoDto(Guid Id, Guid ReviewId, string Url, string AuthorName, int Rating, DateTime CreatedAt);

/// <summary>Tipo de reseña destacada.</summary>
public enum ReviewHighlightKind
{
    /// <summary>Positiva.</summary>
    Positive = 1,

    /// <summary>Crítica.</summary>
    Critical = 2
}

/// <summary>Opinión destacada, al estilo de los marketplaces: la positiva y la crítica más útiles, con fotos primero.</summary>
/// <param name="Review">Reseña.</param>
/// <param name="Kind">Tipo.</param>
public sealed record HighlightedReviewDto(ReviewDto Review, ReviewHighlightKind Kind);

/// <summary>Página de reseñas con su resumen.</summary>
/// <param name="Reviews">Reseñas.</param>
/// <param name="Summary">Resumen.</param>
/// <param name="Sort">Orden.</param>
public sealed record ReviewPageDto(PagedResult<ReviewDto> Reviews, ReviewSummaryDto Summary, ReviewSort Sort)
{
    /// <summary>Reseñas destacadas.</summary>
    public IReadOnlyList<HighlightedReviewDto> Highlights { get; init; } = [];

    /// <summary>Fotos de los clientes.</summary>
    public IReadOnlyList<CustomerPhotoDto> CustomerPhotos { get; init; } = [];

    /// <summary>Total de fotos de clientes.</summary>
    public int TotalCustomerPhotos { get; init; }
}

/// <summary>Fotos nuevas y fotos a quitar al guardar una reseña.</summary>
/// <param name="Added">Elementos nuevos.</param>
/// <param name="RemovedIds">Identificadores eliminados.</param>
public sealed record ReviewPhotoChanges(IReadOnlyList<ImageUpload> Added, IReadOnlyCollection<Guid> RemovedIds)
{
    /// <summary>Sin valor.</summary>
    public static ReviewPhotoChanges None { get; } = new([], []);
}

/// <summary>Fila del listado administrativo de reseñas.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="BusinessSlug">Slug del negocio.</param>
/// <param name="AuthorEmail">Correo del autor.</param>
/// <param name="Rating">Calificación.</param>
/// <param name="Comment">Comentario.</param>
/// <param name="Status">Estado.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="OpenReports">Reportes abiertos.</param>
public sealed record AdminReviewRow(Guid Id, string BusinessName, string BusinessSlug, string AuthorEmail, int Rating, string Comment, ReviewStatus Status, DateTime CreatedAt, int OpenReports)
{
    /// <summary>Fotos.</summary>
    public IReadOnlyList<ReviewPhotoDto> Photos { get; init; } = [];
}

/// <summary>Persistencia de reseñas.</summary>
public interface IReviewRepository : IRepository<Review>
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Review?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Reseña de un usuario sobre un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Review?> FindByUserAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Igual que <see cref="FindByUserAsync"/> pero con las fotos cargadas (para editar).</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Review?> FindByUserWithPhotosAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Busca una reseña con sus fotos.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Review?> FindWithPhotosAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Reseñas publicadas de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="sort">Orden.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<ReviewDto>> ListPublishedAsync(Guid businessId, ReviewSort sort, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Reseñas publicadas por estrella y cuántas tienen fotos, en una sola consulta.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor calculado.</returns>
    Task<(IReadOnlyDictionary<int, int> Distribution, int WithPhotos)> GetDistributionAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Reseña publicada más útil del rango de calificación: con fotos primero, luego la más detallada y reciente. Sin fotos cargadas.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="minRating">Calificación mínima.</param>
    /// <param name="maxRating">Calificación máxima.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<ReviewDto?> FindMostHelpfulAsync(Guid businessId, int minRating, int maxRating, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Completa las fotos de varias reseñas con una sola consulta.</summary>
    /// <param name="reviews">Reseñas.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<ReviewDto>> WithPhotosAsync(IReadOnlyList<ReviewDto> reviews, CancellationToken cancellationToken = default);

    /// <summary>Fotos de reseñas publicadas, de la más reciente a la más antigua.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<CustomerPhotoDto>> ListCustomerPhotosAsync(Guid businessId, int take, CancellationToken cancellationToken = default);

    /// <summary>Reseñas de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<MyReviewDto>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Reseñas creadas por un usuario desde una fecha.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="sinceUtc">Fecha inicial (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> CountCreatedByUserSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>Busca reseñas.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AdminReviewRow>> SearchAsync(ReviewStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default);
}

/// <summary>Publicación y consulta de reseñas.</summary>
public interface IReviewService
{
    /// <summary>Página de reseñas de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="sort">Orden.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="ReviewPageDto"/>).</returns>
    Task<ReviewPageDto> GetPageAsync(Guid businessId, ReviewSort sort, int page, CancellationToken cancellationToken = default);

    /// <summary>Reseña del usuario actual.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<ReviewDto?> GetViewerReviewAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Publica o edita una reseña.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, CancellationToken cancellationToken = default);

    /// <summary>Crea o edita la reseña del usuario y, en la misma operación, agrega o quita fotos de su experiencia.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="photos">Fotos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, ReviewPhotoChanges photos, CancellationToken cancellationToken = default);

    /// <summary>Elimina una reseña propia.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="reviewId">Identificador de la reseña.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteAsync(Actor actor, Guid reviewId, CancellationToken cancellationToken = default);

    /// <summary>Reseñas del usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<MyReviewDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IReviewService"/>.</summary>
/// <param name="reviews">Dependencia <see cref="IReviewRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="urls">Dependencia <see cref="IAppUrls"/>.</param>
/// <param name="storage">Dependencia <see cref="IFileStorage"/>.</param>
/// <param name="planLimits">Dependencia <see cref="IPlanLimitService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class ReviewService(
    IReviewRepository reviews,
    IBusinessRepository businesses,
    IUserRepository users,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IFileStorage storage,
    IPlanLimitService planLimits,
    IUnitOfWork unitOfWork,
    IClock clock) : IReviewService
{
    private readonly IReviewRepository _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly IAppUrls _urls = urls ?? throw new ArgumentNullException(nameof(urls));
    private readonly IFileStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    private readonly IPlanLimitService _planLimits = planLimits ?? throw new ArgumentNullException(nameof(planLimits));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>Máximo de reseñas nuevas por día.</summary>
    public const int MaxNewReviewsPerDay = 10;

    /// <summary>Elementos por página.</summary>
    public const int PageSize = 10;

    /// <summary>Fotos de clientes que se muestran.</summary>
    public const int CustomerPhotosShown = 12;

    /// <summary>Con menos reseñas no tiene sentido destacar: se ven todas de un vistazo.</summary>
    public const int MinReviewsForHighlights = 3;

    /// <inheritdoc />
    public async Task<ReviewPageDto> GetPageAsync(Guid businessId, ReviewSort sort, int page, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(sort))
        {
            sort = ReviewSort.Newest;
        }

        // Sin plan activo las fotos de reseñas no se muestran (se conservan y reaparecen al activar un plan).
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        var photosEnabled = business is not null && await PhotosEnabledAsync(business, cancellationToken).ConfigureAwait(false);
        if (!photosEnabled && sort == ReviewSort.WithPhotos)
        {
            sort = ReviewSort.Newest;
        }

        var (p, size) = Paging.Normalize(page, PageSize, PageSize, PageSize);
        var list = await _reviews.ListPublishedAsync(businessId, sort, p, size, cancellationToken).ConfigureAwait(false);
        var (distribution, withPhotos) = await _reviews.GetDistributionAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (!photosEnabled)
        {
            withPhotos = 0;
            list = new PagedResult<ReviewDto>(list.Items.Select(r => r with { Photos = [] }).ToList(), list.Page, list.PageSize, list.TotalCount);
        }

        var count = distribution.Values.Sum();
        var average = count == 0 ? 0 : Math.Round((decimal)distribution.Sum(d => d.Key * d.Value) / count, 2);
        var summary = new ReviewSummaryDto(average, count, distribution) { WithPhotosCount = withPhotos };

        var highlights = new List<HighlightedReviewDto>();
        if (count >= MinReviewsForHighlights && p == 1)
        {
            var positive = await _reviews.FindMostHelpfulAsync(businessId, 4, 5, null, cancellationToken).ConfigureAwait(false);
            var critical = await _reviews.FindMostHelpfulAsync(businessId, 1, 3, positive?.Id, cancellationToken).ConfigureAwait(false);
            var picked = new[] { positive, critical }.Where(r => r is not null).Cast<ReviewDto>().ToList();
            var withPhotoList = photosEnabled ? await _reviews.WithPhotosAsync(picked, cancellationToken).ConfigureAwait(false) : picked;
            highlights.AddRange(withPhotoList.Select(r => new HighlightedReviewDto(r, r.Id == positive?.Id ? ReviewHighlightKind.Positive : ReviewHighlightKind.Critical)));
        }

        var photos = summary.WithPhotosCount == 0
            ? new PagedResult<CustomerPhotoDto>([], 1, CustomerPhotosShown, 0)
            : await _reviews.ListCustomerPhotosAsync(businessId, CustomerPhotosShown, cancellationToken).ConfigureAwait(false);

        return new ReviewPageDto(list, summary, sort)
        {
            Highlights = highlights,
            CustomerPhotos = photos.Items,
            TotalCustomerPhotos = photos.TotalCount
        };
    }

    /// <summary>
    /// Las reseñas con fotos son un beneficio de los planes de pago. Los lugares de interés (editoriales, sin plan) siempre las admiten.
    /// </summary>
    private async Task<bool> PhotosEnabledAsync(Business business, CancellationToken cancellationToken) =>
        business.IsPlace || (await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false)).AllowsReviewPhotos;

    /// <inheritdoc />
    public async Task<ReviewDto?> GetViewerReviewAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default)
    {
        var review = await _reviews.FindByUserWithPhotosAsync(businessId, userId, cancellationToken).ConfigureAwait(false);
        return review is null
            ? null
            : new ReviewDto(review.Id, review.UserId, string.Empty, review.Rating, review.Comment, review.CreatedAt, review.EditedAt, review.Status)
            {
                Photos = review.Photos.OrderBy(ph => ph.SortOrder).ThenBy(ph => ph.CreatedAt)
                    .Select(ph => new ReviewPhotoDto(ph.Id, _storage.GetPublicUrl(ph.StorageKey))).ToList()
            };
    }

    /// <inheritdoc />
    public Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, CancellationToken cancellationToken = default) =>
        SaveAsync(actor, businessId, input, ReviewPhotoChanges.None, cancellationToken);

    /// <inheritdoc />
    public async Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, ReviewPhotoChanges photos, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(actor.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result.Forbidden();
        }

        if (!user.IsEmailVerified)
        {
            return Result.Forbidden(ErrorMessages.DebesVerificarTuCorreoAntesDeEscribirResenas);
        }

        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || business.Status != BusinessStatus.Published)
        {
            return Result.NotFound();
        }

        if (business.IsOwnedBy(actor.UserId))
        {
            return Result.Invalid(ErrorMessages.NoPuedesResenarTuPropioNegocio);
        }

        var errors = new ValidationErrors();
        var comment = input.Comment?.Trim() ?? string.Empty;
        errors.AddIf(input.Rating is not (>= Review.MinRating and <= Review.MaxRating), nameof(ReviewInput.Rating), ErrorMessages.LaCalificacionDebeEstarEntre1Y5);
        errors.AddIf(comment.Length is < Review.MinCommentLength or > Review.MaxCommentLength, nameof(ReviewInput.Comment), ErrorMessages.ElComentarioDebeTenerEntre20Y2);
        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var now = _clock.UtcNow;
        var existing = await _reviews.FindByUserWithPhotosAsync(businessId, actor.UserId, cancellationToken).ConfigureAwait(false);
        if (existing?.Status == ReviewStatus.Hidden)
        {
            return Result.Invalid(ErrorMessages.TuResenaFueOcultadaPorModeracionYNo);
        }

        if (photos.Added.Count > 0 && !await PhotosEnabledAsync(business, cancellationToken).ConfigureAwait(false))
        {
            return Result.Invalid(ErrorMessages.EsteNegocioAunNoTieneActivasLasResenas, "Photos");
        }

        var kept = existing?.Photos.Count(ph => !photos.RemovedIds.Contains(ph.Id)) ?? 0;
        if (kept + photos.Added.Count > ReviewPhoto.MaxPerReview)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.PuedesAdjuntarHastaFotosPorResena, ReviewPhoto.MaxPerReview), "Photos");
        }

        if (existing is null && await _reviews.CountCreatedByUserSinceAsync(actor.UserId, now.AddDays(-1), cancellationToken).ConfigureAwait(false) >= MaxNewReviewsPerDay)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.AlcanzasteElLimiteDeResenasNuevasEn24, MaxNewReviewsPerDay));
        }

        // Las fotos se validan por completo (tamaño y firma real) antes de escribir nada en el almacenamiento.
        var prepared = new List<PreparedImage>();
        try
        {
            foreach (var upload in photos.Added)
            {
                var (image, error) = await PreparedImage.ReadAsync(upload, cancellationToken).ConfigureAwait(false);
                if (error is not null)
                {
                    return Result.Invalid(error, "Photos");
                }

                prepared.Add(image!);
            }

            var review = existing ?? new Review { BusinessId = businessId, UserId = actor.UserId };
            review.Rating = input.Rating!.Value;
            review.Comment = comment;
            if (existing is null)
            {
                _reviews.Add(review);
            }
            else
            {
                review.EditedAt = now;
            }

            var removedKeys = new List<string>();
            foreach (var photo in review.Photos.Where(ph => photos.RemovedIds.Contains(ph.Id)).ToList())
            {
                removedKeys.Add(photo.StorageKey);
                review.Photos.Remove(photo);
            }

            var savedKeys = new List<string>();
            var order = review.Photos.Count == 0 ? 0 : review.Photos.Max(ph => ph.SortOrder) + 1;
            foreach (var image in prepared)
            {
                image.Buffer.Position = 0;
                var key = await _storage.SaveAsync(image.Buffer, $"reviews/{businessId:N}", image.Extension, cancellationToken).ConfigureAwait(false);
                savedKeys.Add(key);
                review.Photos.Add(new ReviewPhoto
                {
                    ReviewId = review.Id,
                    BusinessId = businessId,
                    StorageKey = key,
                    ContentType = image.ContentType,
                    SizeBytes = image.Buffer.Length,
                    SortOrder = order++,
                    CreatedAt = now
                });
            }

            if (existing is null && business.OwnerId is { } ownerId)
            {
                var owner = await _users.FindByIdAsync(ownerId, cancellationToken).ConfigureAwait(false);
                if (owner is { Status: UserStatus.Active })
                {
                    _emailQueue.Enqueue(owner.Email, EmailTemplates.NewReview(owner.DisplayName, business.Name, review.Rating,
                        _urls.BusinessPage(business.Slug) + "#resenas", savedKeys.Count));
                }
            }

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (UniqueConstraintException)
            {
                // Dos envíos simultáneos de la primera reseña (doble clic, dos pestañas): gana el primero.
                await DeleteFilesAsync(savedKeys).ConfigureAwait(false);
                return Result.Invalid(ErrorMessages.YaPublicasteUnaResenaParaEsteLugarRecarga);
            }
            catch
            {
                await DeleteFilesAsync(savedKeys).ConfigureAwait(false);
                throw;
            }

            await DeleteFilesAsync(removedKeys).ConfigureAwait(false);
        }
        finally
        {
            foreach (var image in prepared)
            {
                await image.Buffer.DisposeAsync().ConfigureAwait(false);
            }
        }

        await _businesses.RecalculateRatingAsync(businessId, cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteAsync(Actor actor, Guid reviewId, CancellationToken cancellationToken = default)
    {
        var review = await _reviews.FindWithPhotosAsync(reviewId, cancellationToken).ConfigureAwait(false);
        if (review is null || (review.UserId != actor.UserId && !actor.IsAdmin))
        {
            return Result.NotFound();
        }

        var keys = review.Photos.Select(ph => ph.StorageKey).ToList();
        _reviews.Remove(review);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await DeleteFilesAsync(keys).ConfigureAwait(false);
        await _businesses.RecalculateRatingAsync(review.BusinessId, cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<MyReviewDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _reviews.ListByUserAsync(userId, cancellationToken);

    private async Task DeleteFilesAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            await _storage.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
        }
    }

    /// <summary>Imagen leída en memoria y validada por tamaño y firma (JPEG, PNG o WebP).</summary>
    private sealed record PreparedImage(MemoryStream Buffer, string ContentType, string Extension)
    {
        public static async Task<(PreparedImage? Image, string? Error)> ReadAsync(ImageUpload upload, CancellationToken cancellationToken)
        {
            if (upload.Length <= 0)
            {
                return (null, "Una de las fotos está vacía.");
            }

            if (upload.Length > ImageSignature.MaxBytes)
            {
                return (null, "Cada foto puede pesar hasta 5 MB.");
            }

            var buffer = new MemoryStream();
            await upload.Content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (buffer.Length > ImageSignature.MaxBytes)
            {
                await buffer.DisposeAsync().ConfigureAwait(false);
                return (null, "Cada foto puede pesar hasta 5 MB.");
            }

            var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
            if (type is null)
            {
                await buffer.DisposeAsync().ConfigureAwait(false);
                return (null, "Formato de foto no permitido. Usa imágenes JPEG, PNG o WebP.");
            }

            return (new PreparedImage(buffer, type.Value.ContentType, type.Value.Extension), null);
        }
    }
}
