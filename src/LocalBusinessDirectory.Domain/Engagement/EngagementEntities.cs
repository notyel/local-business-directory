using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Domain.Engagement;

public enum ReviewStatus
{
    Published = 1,
    Hidden = 2
}

public class Review : Entity, IAuditable
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int MinCommentLength = 20;
    public const int MaxCommentLength = 2000;

    public Guid BusinessId { get; set; }
    public Guid UserId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public ReviewStatus Status { get; set; } = ReviewStatus.Published;
    public string? ModerationNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? EditedAt { get; set; }

    public Business Business { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<ReviewPhoto> Photos { get; set; } = new List<ReviewPhoto>();
}

/// <summary>Foto de la experiencia de una persona en el negocio o lugar, adjunta a su reseña.</summary>
public class ReviewPhoto : Entity
{
    public const int MaxPerReview = 4;
    public const int MaxCaptionLength = 150;

    public Guid ReviewId { get; set; }

    /// <summary>Desnormalizado para listar las fotos de clientes de una ficha sin pasar por las reseñas.</summary>
    public Guid BusinessId { get; set; }

    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public Review Review { get; set; } = null!;
}

public class Favorite
{
    public Guid UserId { get; set; }
    public Guid BusinessId { get; set; }
    public DateTime CreatedAt { get; set; }
    public Business Business { get; set; } = null!;
}

public enum ReportTargetType
{
    Business = 1,
    Review = 2
}

public enum ReportReason
{
    FalseInformation = 1,
    Duplicate = 2,
    PermanentlyClosed = 3,
    Inappropriate = 4,
    Fraud = 5,
    Offensive = 6,
    Spam = 7,
    ConflictOfInterest = 8,
    FakeReview = 9,
    Other = 99
}

public enum ReportStatus
{
    Open = 1,
    Resolved = 2,
    Dismissed = 3
}

public class Report : Entity
{
    public ReportTargetType TargetType { get; set; }
    public Guid? BusinessId { get; set; }
    public Guid? ReviewId { get; set; }
    public Guid ReporterId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Details { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public Guid? ResolvedById { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime CreatedAt { get; set; }

    public Business? Business { get; set; }
    public Review? Review { get; set; }
    public User Reporter { get; set; } = null!;

    public static IReadOnlyList<ReportReason> BusinessReasons { get; } =
        [ReportReason.FalseInformation, ReportReason.Duplicate, ReportReason.PermanentlyClosed, ReportReason.Inappropriate, ReportReason.Fraud, ReportReason.Other];

    public static IReadOnlyList<ReportReason> ReviewReasons { get; } =
        [ReportReason.Offensive, ReportReason.Spam, ReportReason.ConflictOfInterest, ReportReason.FakeReview, ReportReason.Other];
}

public enum ClaimStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public class OwnershipClaim : Entity
{
    public Guid BusinessId { get; set; }
    public Guid ClaimantId { get; set; }
    public string Position { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string Evidence { get; set; } = string.Empty;
    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;
    public Guid? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAt { get; set; }

    public Business Business { get; set; } = null!;
    public User Claimant { get; set; } = null!;
}
