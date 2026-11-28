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
[Route("lugares")]
public sealed class PlacesController(
    IDirectoryService directory,
    IReviewService reviews,
    IFavoriteService favorites,
    IAnalyticsService analytics) : AppController
{
    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug, [FromQuery(Name = "orden")] ReviewSort sort, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lookup = await directory.GetDetailAsync(slug, userId, User.IsAdmin(), cancellationToken);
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

        var model = new BusinessPageViewModel
        {
            Detail = detail,
            Reviews = await reviews.GetPageAsync(data.Id, sort, page, cancellationToken),
            ViewerReview = userId is { } uid ? await reviews.GetViewerReviewAsync(data.Id, uid, cancellationToken) : null,
            IsFavorite = userId is { } fid && await favorites.IsFavoriteAsync(fid, data.Id, cancellationToken),
            IsAuthenticated = userId is not null,
            EmailVerified = User.IsEmailVerified(),
            NearbyPlaces = await directory.GetNearbyAsync(data.Latitude, data.Longitude, data.Id, ListingKind.Place, 4, cancellationToken),
            NearbyBusinesses = await directory.GetNearbyAsync(data.Latitude, data.Longitude, data.Id, ListingKind.Business, 4, cancellationToken)
        };

        if (detail.IsPubliclyVisible && !VisitorId.IsBot(HttpContext))
        {
            await analytics.RecordAsync(data.Id, BusinessEventType.View, VisitorId.GetOrCreate(HttpContext), userId, cancellationToken);
        }

        var place = data.Place;
        ViewData["Title"] = place?.SeoTitle ?? $"{data.Name}, {data.MunicipalityName}: historia, horarios y cómo llegar";
        ViewData["Description"] = place?.SeoDescription ?? data.ShortDescription;
        ViewData["Canonical"] = data.Url;
        ViewData["OgImage"] = detail.CoverUrl ?? detail.Gallery.FirstOrDefault().Url ?? detail.LogoUrl;
        ViewData["OgType"] = "place";
        if (!detail.IsPubliclyVisible || page > 1 || sort != ReviewSort.Newest)
        {
            ViewData["Robots"] = "noindex,follow";
        }

        return View(model);
    }
}
