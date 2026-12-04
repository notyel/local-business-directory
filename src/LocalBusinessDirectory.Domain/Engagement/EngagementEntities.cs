using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Domain.Engagement;

/// <summary>Estado de una reseña.</summary>
public enum ReviewStatus
{
    /// <summary>Publicada.</summary>
    Published = 1,

    /// <summary>Oculta por moderación.</summary>
    Hidden = 2
}

/// <summary>Reseña de un negocio.</summary>
public class Review : Entity, IAuditable
{
    /// <summary>Calificación mínima.</summary>
    public const int MinRating = 1;

    /// <summary>Calificación máxima.</summary>
    public const int MaxRating = 5;

    /// <summary>Longitud mínima del comentario.</summary>
    public const int MinCommentLength = 20;

    /// <summary>Longitud máxima del comentario.</summary>
    public const int MaxCommentLength = 2000;

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Calificación.</summary>
    public int Rating { get; set; }

    /// <summary>Comentario.</summary>
    public string Comment { get; set; } = string.Empty;

    /// <summary>Estado.</summary>
    public ReviewStatus Status { get; set; } = ReviewStatus.Published;

    /// <summary>Nota de moderación.</summary>
    public string? ModerationNote { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; }

    /// <summary>Momento de la última edición (UTC).</summary>
    public DateTime? EditedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business Business { get; set; } = null!;

    /// <summary>Usuario.</summary>
    public User User { get; set; } = null!;

    /// <summary>Fotos.</summary>
    public ICollection<ReviewPhoto> Photos { get; set; } = new List<ReviewPhoto>();
}

/// <summary>Foto de la experiencia de una persona en el negocio o lugar, adjunta a su reseña.</summary>
public class ReviewPhoto : Entity
{
    /// <summary>Máximo de fotos por reseña.</summary>
    public const int MaxPerReview = 4;

    /// <summary>Longitud máxima de la leyenda.</summary>
    public const int MaxCaptionLength = 150;

    /// <summary>Identificador de la reseña.</summary>
    public Guid ReviewId { get; set; }

    /// <summary>Desnormalizado para listar las fotos de clientes de una ficha sin pasar por las reseñas.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Clave del archivo.</summary>
    public string StorageKey { get; set; } = string.Empty;

    /// <summary>Tipo de contenido.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Tamaño en bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Reseña.</summary>
    public Review Review { get; set; } = null!;
}

/// <summary>Negocio guardado por un usuario.</summary>
public class Favorite
{
    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business Business { get; set; } = null!;
}

/// <summary>Tipo de contenido reportado.</summary>
public enum ReportTargetType
{
    /// <summary>Negocio.</summary>
    Business = 1,

    /// <summary>Reseña.</summary>
    Review = 2
}

/// <summary>Motivo de un reporte.</summary>
public enum ReportReason
{
    /// <summary>Información falsa o incorrecta.</summary>
    FalseInformation = 1,

    /// <summary>Negocio duplicado.</summary>
    Duplicate = 2,

    /// <summary>Cerrado permanentemente.</summary>
    PermanentlyClosed = 3,

    /// <summary>Contenido inapropiado.</summary>
    Inappropriate = 4,

    /// <summary>Fraude o suplantación.</summary>
    Fraud = 5,

    /// <summary>Lenguaje ofensivo.</summary>
    Offensive = 6,

    /// <summary>Spam o publicidad.</summary>
    Spam = 7,

    /// <summary>Conflicto de interés.</summary>
    ConflictOfInterest = 8,

    /// <summary>Reseña falsa.</summary>
    FakeReview = 9,

    /// <summary>Otro motivo.</summary>
    Other = 99
}

/// <summary>Estado de un reporte.</summary>
public enum ReportStatus
{
    /// <summary>Abierto.</summary>
    Open = 1,

    /// <summary>Resuelto.</summary>
    Resolved = 2,

    /// <summary>Descartado.</summary>
    Dismissed = 3
}

/// <summary>Reporte de un negocio o reseña.</summary>
public class Report : Entity
{
    /// <summary>Tipo de lo reportado.</summary>
    public ReportTargetType TargetType { get; set; }

    /// <summary>Identificador del negocio.</summary>
    public Guid? BusinessId { get; set; }

    /// <summary>Identificador de la reseña.</summary>
    public Guid? ReviewId { get; set; }

    /// <summary>Identificador de quien reporta.</summary>
    public Guid ReporterId { get; set; }

    /// <summary>Motivo.</summary>
    public ReportReason Reason { get; set; }

    /// <summary>Detalle.</summary>
    public string? Details { get; set; }

    /// <summary>Estado.</summary>
    public ReportStatus Status { get; set; } = ReportStatus.Open;

    /// <summary>Identificador de quien resolvió.</summary>
    public Guid? ResolvedById { get; set; }

    /// <summary>Momento de la resolución (UTC).</summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>Nota de la resolución.</summary>
    public string? ResolutionNote { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business? Business { get; set; }

    /// <summary>Reseña.</summary>
    public Review? Review { get; set; }

    /// <summary>Usuario que reporta.</summary>
    public User Reporter { get; set; } = null!;

    /// <summary>Motivos para reportar un negocio.</summary>
    public static IReadOnlyList<ReportReason> BusinessReasons { get; } =
        [ReportReason.FalseInformation, ReportReason.Duplicate, ReportReason.PermanentlyClosed, ReportReason.Inappropriate, ReportReason.Fraud, ReportReason.Other];

    /// <summary>Motivos para reportar una reseña.</summary>
    public static IReadOnlyList<ReportReason> ReviewReasons { get; } =
        [ReportReason.Offensive, ReportReason.Spam, ReportReason.ConflictOfInterest, ReportReason.FakeReview, ReportReason.Other];
}

/// <summary>Estado de una reclamación de propiedad.</summary>
public enum ClaimStatus
{
    /// <summary>Pendiente.</summary>
    Pending = 1,

    /// <summary>Aprobada.</summary>
    Approved = 2,

    /// <summary>Rechazada.</summary>
    Rejected = 3
}

/// <summary>Reclamación de propiedad de un negocio.</summary>
public class OwnershipClaim : Entity
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Identificador de quien reclama.</summary>
    public Guid ClaimantId { get; set; }

    /// <summary>Posición.</summary>
    public string Position { get; set; } = string.Empty;

    /// <summary>Teléfono de contacto.</summary>
    public string ContactPhone { get; set; } = string.Empty;

    /// <summary>Evidencia de la reclamación.</summary>
    public string Evidence { get; set; } = string.Empty;

    /// <summary>Estado.</summary>
    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;

    /// <summary>Identificador de quien revisó.</summary>
    public Guid? ReviewedById { get; set; }

    /// <summary>Momento de la revisión (UTC).</summary>
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Nota de la revisión.</summary>
    public string? ReviewNote { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business Business { get; set; } = null!;

    /// <summary>Usuario que reclama.</summary>
    public User Claimant { get; set; } = null!;
}
