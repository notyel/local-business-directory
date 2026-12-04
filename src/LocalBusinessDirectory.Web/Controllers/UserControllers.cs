using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Models;
using LocalBusinessDirectory.Web.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LocalBusinessDirectory.Web.Controllers;

/// <summary>Gestión de los negocios del usuario.</summary>
/// <param name="businesses">Dependencia <see cref="IBusinessService"/>.</param>
/// <param name="gallery">Dependencia <see cref="IGalleryService"/>.</param>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
/// <param name="analytics">Dependencia <see cref="IAnalyticsService"/>.</param>
/// <param name="billing">Dependencia <see cref="IBillingService"/>.</param>
[Authorize]
[Route("mis-negocios")]
public sealed class MyBusinessesController(
    IBusinessService businesses,
    IGalleryService gallery,
    ICategoryService categories,
    IGeographyService geography,
    IAnalyticsService analytics,
    IBillingService billing) : AppController
{
    private readonly IBusinessService _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IGalleryService _gallery = gallery ?? throw new ArgumentNullException(nameof(gallery));
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));
    private readonly IAnalyticsService _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
    private readonly IBillingService _billing = billing ?? throw new ArgumentNullException(nameof(billing));

    /// <summary>Lista los negocios del usuario.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Mis negocios";
        ViewData["Robots"] = "noindex";
        return View(await _businesses.ListOwnedAsync(CurrentUserId, cancellationToken));
    }

    /// <summary>Registra un negocio.</summary>
    /// <param name="tipo">Filtro por tipo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("registrar")]
    public async Task<IActionResult> Register([FromQuery] string? tipo, CancellationToken cancellationToken)
    {
        if (!User.IsEmailVerified())
        {
            FlashError(ErrorMessages.VerificaTuCorreoElectronicoParaRegistrarUnNegocio);
            return RedirectToAction(nameof(Index));
        }

        // Los lugares de interés solo los registran administradores (/mis-negocios/registrar?tipo=lugar).
        var kind = tipo == "lugar" && User.IsAdmin() ? ListingKind.Place : ListingKind.Business;
        return View("Form", await BuildFormAsync(new BusinessInput { Kind = kind }, null, cancellationToken));
    }

    /// <summary>Registra un negocio.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("registrar")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> Register([Bind(Prefix = "Input")] BusinessInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _businesses.RegisterAsync(CurrentActor, input, cancellationToken);
            if (result.Succeeded)
            {
                if (result.Value!.Status == BusinessStatus.UnderReview)
                {
                    FlashError(ErrorMessages.TuNegocioQuedoEnRevisionPorqueSeParece);
                    return RedirectToAction(nameof(Manage), new { id = result.Value.Id });
                }

                Flash(input.Kind == ListingKind.Place
                    ? UserMessages.ElLugarDeInteresYaEstaPublicadoAgrega
                    : UserMessages.TuNegocioYaEstaPublicadoCompletaHorariosFotos);
                return RedirectToAction(nameof(Manage), new { id = result.Value.Id });
            }

            if (HandleStatus(result) is { } status)
            {
                if (result.Status == ResultStatus.Forbidden)
                {
                    FlashError(result.FirstError);
                    return RedirectToAction(nameof(Index));
                }

                return status;
            }

            AddErrors(result, "Input");
        }

        return View("Form", await BuildFormAsync(input, null, cancellationToken));
    }

    /// <summary>Muestra el resumen del negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Manage(Guid id, CancellationToken cancellationToken)
    {
        var edit = await _businesses.GetForEditAsync(CurrentActor, id, cancellationToken);
        if (!edit.Succeeded)
        {
            return NotFound();
        }

        ViewData["Title"] = edit.Value!.Input.Name;
        ViewData["Robots"] = "noindex";
        ViewData["Plan"] = (await _billing.GetBusinessBillingAsync(CurrentActor, id, cancellationToken)).Value?.CurrentPlan;
        return View(edit.Value);
    }

    /// <summary>Edita un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}/editar")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var edit = await _businesses.GetForEditAsync(CurrentActor, id, cancellationToken);
        if (!edit.Succeeded)
        {
            return NotFound();
        }

        return View("Form", await BuildFormAsync(edit.Value!.Input, edit.Value, cancellationToken));
    }

    /// <summary>Edita un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/editar")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> Edit(Guid id, [Bind(Prefix = "Input")] BusinessInput input, CancellationToken cancellationToken)
    {
        var current = await _businesses.GetForEditAsync(CurrentActor, id, cancellationToken);
        if (!current.Succeeded)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _businesses.UpdateAsync(CurrentActor, id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.LosCambiosSeGuardaron);
                return RedirectToAction(nameof(Manage), new { id });
            }

            if (HandleStatus(result) is { } status)
            {
                return status;
            }

            AddErrors(result, "Input");
        }

        return View("Form", await BuildFormAsync(input, current.Value, cancellationToken));
    }

    /// <summary>Publica o despublica el negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="publish">Si se publica.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/visibilidad")]
    public async Task<IActionResult> Visibility(Guid id, bool publish, CancellationToken cancellationToken)
    {
        var result = await _businesses.SetVisibilityAsync(CurrentActor, id, publish, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(publish ? UserMessages.ElNegocioVuelveAEstarPublicado : UserMessages.ElNegocioSeDespublicoYYaNoAparece);
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Manage), new { id });
    }

    /// <summary>Muestra el horario.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}/horarios")]
    public async Task<IActionResult> Schedule(Guid id, CancellationToken cancellationToken)
    {
        var schedule = await _businesses.GetScheduleAsync(CurrentActor, id, cancellationToken);
        if (!schedule.Succeeded)
        {
            return NotFound();
        }

        ViewData["Title"] = "Horarios";
        ViewData["Robots"] = "noindex";
        return View(new ScheduleViewModel { Schedule = schedule.Value! });
    }

    /// <summary>Guarda el horario semanal.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="intervals">Intervalos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/horarios")]
    public async Task<IActionResult> SaveSchedule(Guid id, List<HourIntervalInput> intervals, CancellationToken cancellationToken)
    {
        var result = await _businesses.SaveWeeklyHoursAsync(CurrentActor, id, intervals ?? [], cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.LosHorariosSeGuardaron);
        }
        else
        {
            FlashError(string.Join(" ", result.Errors.Select(e => e.Message)));
        }

        return RedirectToAction(nameof(Schedule), new { id });
    }

    /// <summary>Agrega una excepción de horario.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/horarios/excepciones")]
    public async Task<IActionResult> AddException(Guid id, [Bind(Prefix = "NewException")] HourExceptionInput input, CancellationToken cancellationToken)
    {
        var result = await _businesses.AddExceptionAsync(CurrentActor, id, input, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.LaExcepcionDeHorarioSeAgrego);
        }
        else
        {
            FlashError(string.Join(" ", result.Errors.Select(e => e.Message)));
        }

        return RedirectToAction(nameof(Schedule), new { id });
    }

    /// <summary>Elimina una excepción de horario.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="exceptionId">Identificador de la excepción.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/horarios/excepciones/{exceptionId:guid}/eliminar")]
    public async Task<IActionResult> RemoveException(Guid id, Guid exceptionId, CancellationToken cancellationToken)
    {
        var result = await _businesses.RemoveExceptionAsync(CurrentActor, id, exceptionId, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        Flash(UserMessages.LaExcepcionSeElimino);
        return RedirectToAction(nameof(Schedule), new { id });
    }

    /// <summary>Muestra los productos y servicios.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="categoria">Filtro por categoría.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}/servicios")]
    public async Task<IActionResult> Services(Guid id, [FromQuery(Name = "categoria")] string? categoria, CancellationToken cancellationToken)
    {
        var services = await _businesses.GetServicesAsync(CurrentActor, id, cancellationToken);
        if (!services.Succeeded)
        {
            return NotFound();
        }

        ViewData["Title"] = "Servicios y productos";
        ViewData["Robots"] = "noindex";
        var filter = ServicesViewModel.ParseFilter(categoria, services.Value!.Categories);
        return View(new ServicesViewModel
        {
            Services = services.Value!,
            Filter = filter,
            NewService = new ServiceInput { CategoryId = filter is { } f && f != Guid.Empty ? f : null }
        });
    }

    /// <summary>Crea una categoría de productos.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="name">Nombre.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/categorias")]
    public async Task<IActionResult> AddOfferingCategory(Guid id, string? name, CancellationToken cancellationToken)
    {
        var result = await _businesses.AddOfferingCategoryAsync(CurrentActor, id, name ?? string.Empty, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.LaCategoriaSeCreo, cancellationToken);
    }

    /// <summary>Cambia el nombre de una categoría de productos.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="name">Nombre.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/categorias/{categoryId:guid}")]
    public async Task<IActionResult> RenameOfferingCategory(Guid id, Guid categoryId, string? name, CancellationToken cancellationToken)
    {
        var result = await _businesses.RenameOfferingCategoryAsync(CurrentActor, id, categoryId, name ?? string.Empty, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.LaCategoriaSeRenombro, cancellationToken);
    }

    /// <summary>Cambia el orden de una categoría de productos.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="direction">Dirección del movimiento.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/categorias/{categoryId:guid}/mover")]
    public async Task<IActionResult> MoveOfferingCategory(Guid id, Guid categoryId, int direction, CancellationToken cancellationToken)
    {
        var result = await _businesses.MoveOfferingCategoryAsync(CurrentActor, id, categoryId, direction, cancellationToken);
        return await AfterServiceChange(id, result, null, cancellationToken);
    }

    /// <summary>Elimina una categoría de productos.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/categorias/{categoryId:guid}/eliminar")]
    public async Task<IActionResult> DeleteOfferingCategory(Guid id, Guid categoryId, CancellationToken cancellationToken)
    {
        var result = await _businesses.DeleteOfferingCategoryAsync(CurrentActor, id, categoryId, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.LaCategoriaSeEliminoSusProductosQuedaronSin, cancellationToken, keepFilter: false);
    }

    /// <summary>Crea categorías a partir de las descripciones.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/categorias/desde-descripciones")]
    public async Task<IActionResult> CategoriesFromDescriptions(Guid id, CancellationToken cancellationToken)
    {
        var result = await _businesses.CreateCategoriesFromDescriptionsAsync(CurrentActor, id, cancellationToken);
        return await AfterServiceChange(id, result, result.Succeeded ? UserMessages.Format(UserMessages.CreamosYOrdenamosTusProductos, Format.Plural(result.Value, "categoría", "categorías")) : null, cancellationToken);
    }

    /// <summary>Asigna productos a una categoría.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="serviceIds">Identificadores de los productos y servicios.</param>
    /// <param name="targetCategory">Categoría de destino.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/mover")]
    public async Task<IActionResult> AssignOfferings(Guid id, [FromForm] List<Guid> serviceIds, [FromForm] string? targetCategory, CancellationToken cancellationToken)
    {
        Guid? categoryId = Guid.TryParse(targetCategory, out var parsed) ? parsed : null;
        var result = await _businesses.AssignOfferingsAsync(CurrentActor, id, serviceIds, categoryId, cancellationToken);
        return await AfterServiceChange(id, result, result.Succeeded ? UserMessages.Format(UserMessages.Moviste, Format.Plural(result.Value, "producto", "productos")) : null, cancellationToken);
    }

    /// <summary>Agrega un producto o servicio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios")]
    public async Task<IActionResult> AddService(Guid id, [Bind(Prefix = "NewService")] ServiceInput input, CancellationToken cancellationToken)
    {
        var result = await _businesses.AddServiceAsync(CurrentActor, id, input, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.ElServicioSeAgrego, cancellationToken);
    }

    /// <summary>Actualiza un producto o servicio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/{serviceId:guid}")]
    public async Task<IActionResult> UpdateService(Guid id, Guid serviceId, ServiceInput input, CancellationToken cancellationToken)
    {
        var result = await _businesses.UpdateServiceAsync(CurrentActor, id, serviceId, input, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.ElServicioSeActualizo, cancellationToken);
    }

    /// <summary>Elimina un producto o servicio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/{serviceId:guid}/eliminar")]
    public async Task<IActionResult> DeleteService(Guid id, Guid serviceId, CancellationToken cancellationToken)
    {
        var result = await _businesses.DeleteServiceAsync(CurrentActor, id, serviceId, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.ElServicioSeElimino, cancellationToken);
    }

    /// <summary>Sube la foto de un producto.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="file">Archivo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/{serviceId:guid}/fotos")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> UploadServiceImage(Guid id, Guid serviceId, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            FlashError(ErrorMessages.SeleccionaUnaImagen);
            return RedirectToAction(nameof(Services), new { id });
        }

        await using var stream = file.OpenReadStream();
        var result = await _gallery.UploadServiceImageAsync(CurrentActor, id, serviceId, new ImageUpload(stream, file.Length, null), cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.LaFotoDelProductoSeSubio, cancellationToken);
    }

    /// <summary>Elimina la foto de un producto.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/servicios/{serviceId:guid}/fotos/{imageId:guid}/eliminar")]
    public async Task<IActionResult> DeleteServiceImage(Guid id, Guid serviceId, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _gallery.DeleteServiceImageAsync(CurrentActor, id, serviceId, imageId, cancellationToken);
        return await AfterServiceChange(id, result, UserMessages.LaFotoDelProductoSeElimino, cancellationToken);
    }

    /// <summary>Cambia la plantilla de la galería.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="layout">Plantilla.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/galeria/plantilla")]
    public async Task<IActionResult> SetGalleryLayout(Guid id, GalleryLayout layout, CancellationToken cancellationToken)
    {
        var result = await _gallery.SetLayoutAsync(CurrentActor, id, layout, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.Format(UserMessages.TuGaleriaAhoraUsaLaPlantilla, GalleryLayouts.Name(layout)));
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Gallery), new { id });
    }

    /// <summary>Muestra la galería.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="freePhotos">Si se muestra el banco de fotos libres.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}/galeria")]
    public async Task<IActionResult> Gallery(Guid id, [FromQuery(Name = "fotos-libres")] bool freePhotos, [FromQuery(Name = "q")] string? query, CancellationToken cancellationToken)
    {
        var model = await _gallery.GetAsync(CurrentActor, id, cancellationToken);
        if (!model.Succeeded)
        {
            return NotFound();
        }

        // Lugares de interés: búsqueda de fotos con licencia libre (Wikimedia Commons) para alimentar la galería.
        if (model.Value!.IsPlace && freePhotos)
        {
            var search = await _gallery.SearchFreePhotosAsync(CurrentActor, id, query, cancellationToken);
            if (search.Succeeded)
            {
                ViewData["FreePhotos"] = search.Value;
            }
        }

        ViewData["Title"] = model.Value.IsPlace ? "Fotos del lugar" : "Fotos y logo";
        ViewData["Robots"] = "noindex";
        return View(model.Value);
    }

    /// <summary>Importa fotos libres.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="photos">Fotos.</param>
    /// <param name="q">Texto buscado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/galeria/fotos-libres")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> ImportFreePhotos(Guid id, [FromForm(Name = "photo")] List<string>? photos, string? q, CancellationToken cancellationToken)
    {
        var result = await _gallery.ImportFreePhotosAsync(CurrentActor, id, photos ?? [], cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (!result.Succeeded)
        {
            FlashError(result.FirstError);
            return Redirect($"/mis-negocios/{id}/galeria?fotos-libres=true&q={Uri.EscapeDataString(q ?? string.Empty)}#fotos-libres");
        }

        var value = result.Value!;
        if (value.Imported > 0)
        {
            Flash(UserMessages.Format(UserMessages.SeConSusCreditosALaGaleria, value.Imported == 1 ? "agregó 1 foto" : $"agregaron {value.Imported} fotos"));
        }

        if (value.Skipped.Count > 0)
        {
            FlashError(string.Join(" ", value.Skipped.Take(4)) + (value.Skipped.Count > 4 ? $" (y {value.Skipped.Count - 4} más)" : string.Empty));
        }

        return RedirectToAction(nameof(Gallery), new { id });
    }

    /// <summary>Sube una imagen.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="file">Archivo.</param>
    /// <param name="caption">Leyenda.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/galeria")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> Upload(Guid id, ImageKind kind, IFormFile? file, string? caption, CancellationToken cancellationToken)
    {
        // El cargador de imágenes (js/features/uploads.js) sube cada archivo por separado y pide JSON para mostrar
        // el progreso y el error de cada foto; sin JavaScript, el formulario recibe la redirección de siempre.
        var wantsJson = Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
        if (file is null)
        {
            if (wantsJson)
            {
                return BadRequest(new { ok = false, message = "Selecciona una imagen." });
            }

            FlashError(ErrorMessages.SeleccionaUnaImagen);
            return RedirectToAction(nameof(Gallery), new { id });
        }

        await using var stream = file.OpenReadStream();
        var result = await _gallery.UploadAsync(CurrentActor, id, kind, new ImageUpload(stream, file.Length, caption), cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (wantsJson)
        {
            return result.Succeeded
                ? Ok(new { ok = true, message = "La imagen se subió correctamente." })
                : BadRequest(new { ok = false, message = result.FirstError });
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.LaImagenSeSubioCorrectamente);
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Gallery), new { id });
    }

    /// <summary>Actualiza una imagen.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="caption">Leyenda.</param>
    /// <param name="sortOrder">Posición en el orden.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/galeria/{imageId:guid}")]
    public async Task<IActionResult> UpdateImage(Guid id, Guid imageId, string? caption, int sortOrder, CancellationToken cancellationToken)
    {
        var result = await _gallery.UpdateAsync(CurrentActor, id, imageId, caption, sortOrder, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.LaFotoSeActualizo);
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Gallery), new { id });
    }

    /// <summary>Mueve una foto de la galería una posición antes (-1) o después (+1) y renumera el orden.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="direction">Dirección del movimiento.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/galeria/{imageId:guid}/mover")]
    public async Task<IActionResult> MoveImage(Guid id, Guid imageId, int direction, CancellationToken cancellationToken)
    {
        var current = await _gallery.GetAsync(CurrentActor, id, cancellationToken);
        if (HandleStatus(current) is { } status)
        {
            return status;
        }

        var photos = current.Value!.Gallery.OrderBy(p => p.SortOrder).ToList();
        var from = photos.FindIndex(p => p.Id == imageId);
        var to = from + Math.Sign(direction);
        if (from < 0 || to < 0 || to >= photos.Count)
        {
            return RedirectToAction(nameof(Gallery), new { id });
        }

        (photos[from], photos[to]) = (photos[to], photos[from]);
        for (var i = 0; i < photos.Count; i++)
        {
            if (photos[i].SortOrder != i)
            {
                await _gallery.UpdateAsync(CurrentActor, id, photos[i].Id, photos[i].Caption, i, cancellationToken);
            }
        }

        return RedirectToAction(nameof(Gallery), new { id });
    }

    /// <summary>Elimina una imagen.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/galeria/{imageId:guid}/eliminar")]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _gallery.DeleteAsync(CurrentActor, id, imageId, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        Flash(UserMessages.LaImagenSeElimino);
        return RedirectToAction(nameof(Gallery), new { id });
    }

    /// <summary>Muestra las estadísticas.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="days">Días.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}/estadisticas")]
    public async Task<IActionResult> Stats(Guid id, [FromQuery(Name = "dias")] int days, CancellationToken cancellationToken)
    {
        var stats = await _analytics.GetBusinessStatsAsync(CurrentActor, id, days, cancellationToken);
        if (!stats.Succeeded)
        {
            return NotFound();
        }

        ViewData["Title"] = "Estadísticas";
        ViewData["Robots"] = "noindex";
        return View(stats.Value);
    }

    /// <summary>Muestra el plan del negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{id:guid}/plan")]
    public async Task<IActionResult> Plan(Guid id, CancellationToken cancellationToken)
    {
        var model = await _billing.GetBusinessBillingAsync(CurrentActor, id, cancellationToken);
        if (!model.Succeeded)
        {
            return NotFound();
        }

        ViewData["Title"] = "Plan y visibilidad";
        ViewData["Robots"] = "noindex";
        ViewData["PaymentInstructions"] = _billing.PaymentInstructions;
        return View(model.Value);
    }

    /// <summary>Solicita un plan.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="planId">Identificador del plan.</param>
    /// <param name="months">Meses.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/plan/suscribir")]
    public async Task<IActionResult> Subscribe(Guid id, int planId, int months, CancellationToken cancellationToken)
    {
        var result = await _billing.RequestSubscriptionAsync(CurrentActor, id, planId, months, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.Format(UserMessages.CreamosLaOrdenTeEnviamosLasInstruccionesDe, result.Value));
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Plan), new { id });
    }

    /// <summary>Solicita destacar un negocio.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="offerId">Identificador de la oferta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/plan/destacar")]
    public async Task<IActionResult> Feature(Guid id, int offerId, CancellationToken cancellationToken)
    {
        var result = await _billing.RequestFeaturedAsync(CurrentActor, id, offerId, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.Format(UserMessages.CreamosLaOrdenElDestacadoSeActivaAl, result.Value));
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Plan), new { id });
    }

    private async Task<IActionResult> AfterServiceChange(Guid id, Result result, string? success, CancellationToken cancellationToken, bool keepFilter = true)
    {
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            if (success is not null)
            {
                Flash(success);
            }
        }
        else
        {
            FlashError(string.Join(" ", result.Errors.Select(e => e.Message)));
        }

        await Task.CompletedTask;
        // Los formularios de la lista envían la categoría que se estaba viendo para volver al mismo filtro.
        string? categoria = keepFilter && Request.HasFormContentType ? Request.Form["categoria"].FirstOrDefault() : null;
        return RedirectToAction(nameof(Services), new { id, categoria = string.IsNullOrWhiteSpace(categoria) ? null : categoria });
    }

    private async Task<BusinessFormViewModel> BuildFormAsync(BusinessInput input, BusinessEditDto? existing, CancellationToken cancellationToken)
    {
        ViewData["Title"] = existing is null ? (input.Kind == ListingKind.Place ? "Registrar lugar de interés" : "Registrar negocio") : $"Editar {existing.Input.Name}";
        ViewData["Robots"] = "noindex";
        var departmentCode = input.DepartmentCode ?? (input.MunicipalityCode is { Length: 5 } m ? m[..2] : null);
        return new BusinessFormViewModel
        {
            Id = existing?.Id,
            Slug = existing?.Slug,
            Status = existing?.Status,
            StatusReason = existing?.StatusReason,
            Input = input,
            Categories = await _categories.GetActiveTreeAsync(cancellationToken),
            Departments = await _geography.GetDepartmentsAsync(cancellationToken),
            Municipalities = departmentCode is null ? [] : await _geography.GetMunicipalitiesAsync(departmentCode, cancellationToken),
            CanChooseKind = existing is null && User.IsAdmin()
        };
    }
}

/// <summary>Órdenes de pago, planes y ofertas.</summary>
/// <param name="billing">Dependencia <see cref="IBillingService"/>.</param>
[Authorize]
[Route("mis-pagos")]
public sealed class BillingController(IBillingService billing) : AppController
{
    private readonly IBillingService _billing = billing ?? throw new ArgumentNullException(nameof(billing));

    /// <summary>Lista las órdenes.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Mis pagos";
        ViewData["Robots"] = "noindex";
        ViewData["PaymentInstructions"] = _billing.PaymentInstructions;
        return View(await _billing.ListMyOrdersAsync(CurrentUserId, cancellationToken));
    }

    /// <summary>Anula una orden.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{id:guid}/anular")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await _billing.CancelOrderAsync(CurrentActor with { IsAdmin = false }, id, "Anulada por el usuario.", cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.LaOrdenSeAnulo);
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Index));
    }
}

/// <summary>Favoritos, reseñas, reportes y reclamaciones del usuario.</summary>
/// <param name="reviews">Dependencia <see cref="IReviewService"/>.</param>
/// <param name="favorites">Dependencia <see cref="IFavoriteService"/>.</param>
/// <param name="reports">Dependencia <see cref="IReportService"/>.</param>
/// <param name="claims">Dependencia <see cref="IOwnershipClaimService"/>.</param>
/// <param name="directory">Dependencia <see cref="IDirectoryService"/>.</param>
[Authorize]
[Route("")]
public sealed class EngagementController(
    IReviewService reviews,
    IFavoriteService favorites,
    IReportService reports,
    IOwnershipClaimService claims,
    IDirectoryService directory) : AppController
{
    private readonly IReviewService _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
    private readonly IFavoriteService _favorites = favorites ?? throw new ArgumentNullException(nameof(favorites));
    private readonly IReportService _reports = reports ?? throw new ArgumentNullException(nameof(reports));
    private readonly IOwnershipClaimService _claims = claims ?? throw new ArgumentNullException(nameof(claims));
    private readonly IDirectoryService _directory = directory ?? throw new ArgumentNullException(nameof(directory));

    /// <summary>Límite del formulario de reseña: hasta 4 fotos de 5 MB más el texto.</summary>
    private const long ReviewFormLimit = (ReviewPhoto.MaxPerReview * ImageSignature.MaxBytes) + (1024 * 1024);

    /// <summary>Publica o edita una reseña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="slug">Slug.</param>
    /// <param name="photos">Fotos.</param>
    /// <param name="removePhotos">Fotos que se eliminan.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("negocios/{id:guid}/resena")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    [RequestSizeLimit(ReviewFormLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ReviewFormLimit)]
    public async Task<IActionResult> SaveReview(Guid id, [Bind(Prefix = "ReviewForm")] ReviewInput input, string slug,
        [FromForm(Name = "photos")] List<IFormFile>? photos, [FromForm(Name = "removePhotos")] List<Guid>? removePhotos, CancellationToken cancellationToken)
    {
        var files = (photos ?? []).Where(f => f.Length > 0).ToList();
        if (files.Count > ReviewPhoto.MaxPerReview)
        {
            FlashError(ErrorMessages.Format(ErrorMessages.PuedesAdjuntarHastaFotosPorResena, ReviewPhoto.MaxPerReview));
            return LocalRedirect($"/negocios/{Uri.EscapeDataString(slug)}#resenas");
        }

        var streams = new List<Stream>();
        Result result;
        try
        {
            var uploads = new List<ImageUpload>();
            foreach (var file in files)
            {
                var stream = file.OpenReadStream();
                streams.Add(stream);
                uploads.Add(new ImageUpload(stream, file.Length, null));
            }

            result = await _reviews.SaveAsync(CurrentActor, id, input, new ReviewPhotoChanges(uploads, removePhotos ?? []), cancellationToken);
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.GraciasTuResenaSePublico);
        }
        else
        {
            FlashError(string.Join(" ", result.Errors.Select(e => e.Message)));
        }

        return LocalRedirect($"/negocios/{Uri.EscapeDataString(slug)}#resenas");
    }

    /// <summary>Elimina una reseña propia.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("resenas/{id:guid}/eliminar")]
    public async Task<IActionResult> DeleteReview(Guid id, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _reviews.DeleteAsync(CurrentActor with { IsAdmin = false }, id, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        Flash(UserMessages.TuResenaSeElimino);
        return RedirectToLocal(returnUrl, nameof(MyReviews), "Engagement");
    }

    /// <summary>Muestra las reseñas propias.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("perfil/resenas")]
    public async Task<IActionResult> MyReviews(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Mis reseñas";
        ViewData["Robots"] = "noindex";
        return View(await _reviews.ListMineAsync(CurrentUserId, cancellationToken));
    }

    /// <summary>Marca o quita un favorito.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="favorite">Si se marca como favorito.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("favoritos/{id:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> ToggleFavorite(Guid id, bool favorite, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _favorites.SetAsync(CurrentUserId, id, favorite, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound();
        }

        if (Request.Headers.XRequestedWith == "fetch")
        {
            return Json(new { isFavorite = result.Value!.IsFavorite, count = result.Value.FavoriteCount });
        }

        Flash(result.Value!.IsFavorite ? UserMessages.AgregadoATusFavoritos : UserMessages.EliminadoDeTusFavoritos);
        return RedirectToLocal(returnUrl, nameof(Favorites), "Engagement");
    }

    /// <summary>Muestra los favoritos.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="type">Tipo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("favoritos")]
    public async Task<IActionResult> Favorites([FromQuery(Name = "pagina")] int page, [FromQuery(Name = "tipo")] string? type, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Mis favoritos";
        ViewData["Robots"] = "noindex";
        ListingKind? kind = type switch { "negocios" => ListingKind.Business, "lugares" => ListingKind.Place, _ => null };
        return View(await _favorites.ListAsync(CurrentUserId, page, kind, cancellationToken));
    }

    /// <summary>Reporta un negocio.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("negocios/{slug}/reportar")]
    public async Task<IActionResult> ReportBusiness(string slug, CancellationToken cancellationToken)
    {
        var detail = (await _directory.GetDetailAsync(slug, CurrentUserId, false, cancellationToken)).Detail;
        if (detail is null || !detail.IsPubliclyVisible)
        {
            return NotFound();
        }

        ViewData["Title"] = "Reportar negocio";
        ViewData["Robots"] = "noindex";
        return View("Report", new ReportFormViewModel
        {
            TargetName = detail.Data.Name,
            BackUrl = $"/negocios/{slug}",
            PostUrl = $"/negocios/{slug}/reportar",
            Reasons = Report.BusinessReasons
        });
    }

    /// <summary>Reporta un negocio.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("negocios/{slug}/reportar")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> ReportBusiness(string slug, [Bind(Prefix = "Input")] ReportInput input, CancellationToken cancellationToken)
    {
        var detail = (await _directory.GetDetailAsync(slug, CurrentUserId, false, cancellationToken)).Detail;
        if (detail is null)
        {
            return NotFound();
        }

        var result = await _reports.ReportBusinessAsync(CurrentActor, detail.Data.Id, input, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.GraciasPorTuReporteNuestroEquipoLoRevisara);
            return LocalRedirect($"/negocios/{Uri.EscapeDataString(slug)}");
        }

        AddErrors(result, "Input");
        ViewData["Title"] = "Reportar negocio";
        return View("Report", new ReportFormViewModel
        {
            TargetName = detail.Data.Name,
            BackUrl = $"/negocios/{slug}",
            PostUrl = $"/negocios/{slug}/reportar",
            Reasons = Report.BusinessReasons,
            Input = input
        });
    }

    /// <summary>Reporta una reseña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("resenas/{id:guid}/reportar")]
    public async Task<IActionResult> ReportReview(Guid id, string slug, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Reportar reseña";
        ViewData["Robots"] = "noindex";
        var name = (await _directory.GetDetailAsync(slug, CurrentUserId, false, cancellationToken)).Detail?.Data.Name;
        if (name is null)
        {
            return NotFound();
        }

        return View("Report", new ReportFormViewModel
        {
            TargetName = $"Reseña en {name}",
            BackUrl = $"/negocios/{slug}#resenas",
            PostUrl = $"/resenas/{id}/reportar?slug={Uri.EscapeDataString(slug)}",
            Reasons = Report.ReviewReasons
        });
    }

    /// <summary>Reporta una reseña.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="slug">Slug.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("resenas/{id:guid}/reportar")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> ReportReview(Guid id, string slug, [Bind(Prefix = "Input")] ReportInput input, CancellationToken cancellationToken)
    {
        var result = await _reports.ReportReviewAsync(CurrentActor, id, input, cancellationToken);
        if (HandleStatus(result) is { } status)
        {
            return status;
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.GraciasPorTuReporteRevisaremosLaResena);
            return LocalRedirect($"/negocios/{Uri.EscapeDataString(slug)}#resenas");
        }

        AddErrors(result, "Input");
        ViewData["Title"] = "Reportar reseña";
        return View("Report", new ReportFormViewModel
        {
            TargetName = "Reseña",
            BackUrl = $"/negocios/{slug}#resenas",
            PostUrl = $"/resenas/{id}/reportar?slug={Uri.EscapeDataString(slug)}",
            Reasons = Report.ReviewReasons,
            Input = input
        });
    }

    /// <summary>Reclama la propiedad de un negocio.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("negocios/{slug}/reclamar")]
    public async Task<IActionResult> Claim(string slug, CancellationToken cancellationToken)
    {
        var detail = (await _directory.GetDetailAsync(slug, CurrentUserId, false, cancellationToken)).Detail;
        if (detail is null || detail.IsOwner)
        {
            return NotFound();
        }

        ViewData["Title"] = $"Reclamar {detail.Data.Name}";
        ViewData["Robots"] = "noindex";
        return View(new ClaimFormViewModel { BusinessName = detail.Data.Name, BusinessSlug = slug });
    }

    /// <summary>Reclama la propiedad de un negocio.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("negocios/{slug}/reclamar")]
    [EnableRateLimiting(RateLimitPolicies.Writes)]
    public async Task<IActionResult> Claim(string slug, [Bind(Prefix = "Input")] ClaimInput input, CancellationToken cancellationToken)
    {
        var detail = (await _directory.GetDetailAsync(slug, CurrentUserId, false, cancellationToken)).Detail;
        if (detail is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _claims.SubmitAsync(CurrentActor, detail.Data.Id, input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.RecibimosTuSolicitudTeNotificaremosPorCorreoCuando);
                return LocalRedirect($"/negocios/{Uri.EscapeDataString(slug)}");
            }

            if (result.Status == ResultStatus.NotFound)
            {
                return NotFound();
            }

            AddErrors(result, "Input");
        }

        ViewData["Title"] = $"Reclamar {detail.Data.Name}";
        return View(new ClaimFormViewModel { BusinessName = detail.Data.Name, BusinessSlug = slug, Input = input });
    }
}
