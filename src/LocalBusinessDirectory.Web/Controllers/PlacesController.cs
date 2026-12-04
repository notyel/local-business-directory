using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace LocalBusinessDirectory.Web.Controllers;

/// <summary>Perfil público de los lugares de interés (monumentos, plazas, playas, museos…).</summary>
/// <param name="directory">Dependencia <see cref="IDirectoryService"/>.</param>
/// <param name="reviews">Dependencia <see cref="IReviewService"/>.</param>
/// <param name="favorites">Dependencia <see cref="IFavoriteService"/>.</param>
/// <param name="analytics">Dependencia <see cref="IAnalyticsService"/>.</param>
[Route("lugares")]
public sealed class PlacesController(
    IDirectoryService directory,
    IReviewService reviews,
    IFavoriteService favorites,
    IAnalyticsService analytics) : AppController
{
    private readonly IDirectoryService _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    private readonly IReviewService _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
    private readonly IFavoriteService _favorites = favorites ?? throw new ArgumentNullException(nameof(favorites));
    private readonly IAnalyticsService _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));

    /// <summary>Muestra la ficha de un lugar.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="sort">Orden.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug, [FromQuery(Name = "orden")] ReviewSort sort, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lookup = await _directory.GetDetailAsync(slug, userId, User.IsAdmin(), cancellationToken);
        if (lookup.RedirectPath is not null)
        {
            return RedirectPermanent(lookup.RedirectPath + Request.QueryString);
        }

        if (lookup.Detail is null)
        {
            return NotFound();
        }

        var detail = lookup.Detail;
        var data = detail.Data;
        if (!data.IsPlace)
        {
            return RedirectPermanent(data.Url + Request.QueryString);
        }

        var nearby = await _directory.GetNearbyGroupsAsync(data.Latitude, data.Longitude, data.Id, businesses: 8, places: 4, cancellationToken);
        var model = new BusinessPageViewModel
        {
            Detail = detail,
            Reviews = await _reviews.GetPageAsync(data.Id, sort, page, cancellationToken),
            ViewerReview = userId is { } uid ? await _reviews.GetViewerReviewAsync(data.Id, uid, cancellationToken) : null,
            IsFavorite = userId is { } fid && await _favorites.IsFavoriteAsync(fid, data.Id, cancellationToken),
            IsAuthenticated = userId is not null,
            EmailVerified = User.IsEmailVerified(),
            NearbyPlaces = nearby.Places,
            NearbyBusinesses = nearby.Businesses
        };

        if (detail.IsPubliclyVisible && !VisitorId.IsBot(HttpContext))
        {
            await _analytics.RecordAsync(data.Id, BusinessEventType.View, VisitorId.GetOrCreate(HttpContext), userId, cancellationToken);
        }

        var place = data.Place;
        ViewData["Title"] = place?.SeoTitle ?? $"{data.Name}, {data.MunicipalityName}: historia, horarios y cómo llegar";
        ViewData["Description"] = place?.SeoDescription ?? data.ShortDescription;
        ViewData["Canonical"] = data.Url;
        ViewData["OgImage"] = detail.CoverUrl ?? detail.Gallery.FirstOrDefault()?.Url ?? detail.LogoUrl;
        ViewData["OgType"] = "place";
        if (!detail.IsPubliclyVisible || page > 1 || sort != ReviewSort.Newest)
        {
            ViewData["Robots"] = "noindex,follow";
        }

        return View(model);
    }
}
