using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.Tools.PlaceContent;

/// <summary>Crea o actualiza un lugar y sincroniza su galería con las fotos de Commons indicadas en los datos.</summary>
internal static class PlaceLoader
{
    public static async Task<bool> LoadAsync(IServiceProvider services, Actor actor, ContentFile data, PlaceContent content, bool skipPhotos)
    {
        Console.WriteLine($"• {content.Name}");
        Guid id;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var businessService = scope.ServiceProvider.GetRequiredService<IBusinessService>();

            var categoryIds = new List<int>();
            foreach (var slug in content.Categories)
            {
                var categoryId = await db.Categories.Where(c => c.Slug == slug).Select(c => (int?)c.Id).FirstOrDefaultAsync();
                if (categoryId is null)
                {
                    Console.Error.WriteLine($"  ✗ categoría desconocida: {slug}");
                    return false;
                }

                categoryIds.Add(categoryId.Value);
            }

            var existingId = await db.Businesses
                .Where(b => b.Kind == ListingKind.Place && b.MunicipalityCode == data.MunicipalityCode && b.Name == content.Name)
                .Select(b => (Guid?)b.Id).FirstOrDefaultAsync();

            BusinessInput input;
            if (existingId is { } current)
            {
                var edit = await businessService.GetForEditAsync(actor, current);
                if (!edit.Succeeded)
                {
                    Console.Error.WriteLine($"  ✗ no se pudo leer la ficha: {edit.FirstError}");
                    return false;
                }

                input = edit.Value!.Input;
            }
            else
            {
                input = new BusinessInput { Kind = ListingKind.Place };
            }

            Apply(input, content, data, categoryIds);
            if (existingId is { } updateId)
            {
                var updated = await businessService.UpdateAsync(actor, updateId, input);
                if (!updated.Succeeded)
                {
                    Console.Error.WriteLine($"  ✗ {Errors(updated)}");
                    return false;
                }

                id = updateId;
                Console.WriteLine("  ✓ contenido actualizado");
            }
            else
            {
                var created = await businessService.RegisterAsync(actor, input);
                if (!created.Succeeded)
                {
                    Console.Error.WriteLine($"  ✗ {Errors(created)}");
                    return false;
                }

                id = created.Value!.Id;
                Console.WriteLine($"  ✓ creado: /lugares/{created.Value.Slug}");
            }
        }

        if (skipPhotos || content.Photos.Count == 0)
        {
            return true;
        }

        return await SyncPhotosAsync(services, actor, id, content);
    }

    private static void Apply(BusinessInput input, PlaceContent content, ContentFile data, List<int> categoryIds)
    {
        input.Kind = ListingKind.Place;
        input.Name = content.Name;
        input.ShortDescription = content.ShortDescription;
        input.Description = content.Description;
        input.PrimaryCategoryId = categoryIds.FirstOrDefault();
        input.SecondaryCategoryIds = categoryIds.Skip(1).ToList();
        input.DepartmentCode = data.DepartmentCode;
        input.MunicipalityCode = data.MunicipalityCode;
        input.Address = content.Address;
        input.Neighborhood = content.Neighborhood;
        input.Latitude = content.Latitude;
        input.Longitude = content.Longitude;
        input.Website = content.Website ?? input.Website;
        input.Place = new PlaceInput
        {
            Type = content.Type,
            History = content.History,
            VisitorInfo = content.VisitorInfo,
            Admission = content.Admission,
            SuggestedDuration = content.SuggestedDuration,
            BestTimeToVisit = content.BestTimeToVisit,
            Accessibility = content.Accessibility,
            FeaturesText = string.Join('\n', content.Features),
            SeoTitle = content.SeoTitle,
            SeoDescription = content.SeoDescription
        };
    }

    private static async Task<bool> SyncPhotosAsync(IServiceProvider services, Actor actor, Guid id, PlaceContent content)
    {
        await using var scope = services.CreateAsyncScope();
        var gallery = scope.ServiceProvider.GetRequiredService<IGalleryService>();
        var current = await gallery.GetAsync(actor, id);
        if (!current.Succeeded)
        {
            Console.Error.WriteLine($"  ✗ galería: {current.FirstError}");
            return false;
        }

        var have = current.Value!.Gallery.Where(p => p.SourceUrl is not null).Select(p => CommonsTitle(p.SourceUrl!)).ToHashSet(StringComparer.Ordinal);
        var missing = content.Photos.Select(p => p.File).Where(f => !have.Contains(Normalize(f))).ToList();
        var ok = true;
        foreach (var batch in missing.Chunk(FreePhotoText.MaxImportPerRequest))
        {
            var imported = await ImportWithRetryAsync(gallery, actor, id, batch);
            if (!imported.Succeeded)
            {
                Console.Error.WriteLine($"  ✗ fotos: {imported.FirstError}");
                ok = false;
                continue;
            }

            Console.WriteLine($"  ✓ {imported.Value!.Imported} fotos importadas");
            foreach (var skipped in imported.Value.Skipped)
            {
                Console.Error.WriteLine($"    · omitida: {skipped}");
            }
        }

        // Leyendas y orden según los datos; las fotos que no vienen de los datos (subidas a mano) quedan al final.
        var refreshed = (await gallery.GetAsync(actor, id)).Value!;
        var byTitle = refreshed.Gallery.Where(p => p.SourceUrl is not null).ToDictionary(p => CommonsTitle(p.SourceUrl!), StringComparer.Ordinal);
        var order = 0;
        var placed = new HashSet<Guid>();
        foreach (var photo in content.Photos)
        {
            if (byTitle.TryGetValue(Normalize(photo.File), out var image))
            {
                var caption = photo.Caption ?? image.Caption;
                if (image.SortOrder != order || image.Caption != caption)
                {
                    await gallery.UpdateAsync(actor, id, image.Id, caption, order);
                }

                placed.Add(image.Id);
                order++;
            }
        }

        foreach (var image in refreshed.Gallery.Where(p => !placed.Contains(p.Id)).OrderBy(p => p.SortOrder))
        {
            if (image.SortOrder != order)
            {
                await gallery.UpdateAsync(actor, id, image.Id, image.Caption, order);
            }

            order++;
        }

        if (content.Layout is { } layout && refreshed.Layout != layout)
        {
            await gallery.SetLayoutAsync(actor, id, layout);
        }

        Console.WriteLine($"  ✓ galería: {placed.Count} de {content.Photos.Count} fotos de los datos, {order} en total");
        return ok && placed.Count == content.Photos.Count;
    }

    private static async Task<Result<FreePhotoImportResult>> ImportWithRetryAsync(IGalleryService gallery, Actor actor, Guid id, IReadOnlyCollection<string> files)
    {
        for (var attempt = 1; ; attempt++)
        {
            var result = await gallery.ImportFreePhotosAsync(actor, id, files);
            // Commons limita la frecuencia de peticiones: se reintenta con espera creciente.
            if (result.Succeeded || attempt == 4 || !result.FirstError.Contains("banco de fotos", StringComparison.Ordinal))
            {
                return result;
            }

            await Task.Delay(TimeSpan.FromSeconds(15 * attempt));
        }
    }

    /// <summary>"https://commons.wikimedia.org/wiki/File:Torre_del_Reloj%2C_Cartagena.jpg" → "File:Torre del Reloj, Cartagena.jpg".</summary>
    private static string CommonsTitle(string sourceUrl)
    {
        var index = sourceUrl.IndexOf("/wiki/", StringComparison.Ordinal);
        return Normalize(index < 0 ? sourceUrl : Uri.UnescapeDataString(sourceUrl[(index + 6)..]));
    }

    private static string Normalize(string title) => title.Replace('_', ' ').Trim();

    private static string Errors(Result result) => string.Join(" | ", result.Errors.Select(e => string.IsNullOrEmpty(e.Field) ? e.Message : $"{e.Field}: {e.Message}"));
}
