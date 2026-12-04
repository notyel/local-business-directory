using LocalBusinessDirectory.Mailing.Resources;
using System.Reflection;
using MimeKit;

namespace LocalBusinessDirectory.Mailing.Implementations;

/// <summary>
/// Imágenes de marca que viajan dentro del correo (partes MIME relacionadas, <c>cid:</c>). Así se ven aunque el sitio
/// corra en localhost y sin depender de que el cliente descargue imágenes remotas. Van en PNG: SVG y WebP no se
/// muestran en varios clientes (Gmail, Outlook de escritorio).
/// </summary>
public static class MailAssets
{
    /// <summary>Isotipo de Nayuba (flecha de ubicación), para la cabecera.</summary>
    public const string NayubaIcon = "nayuba-icono.png";

    /// <summary>Logotipo blanco de Nakanaba, para la franja oscura del pie.</summary>
    public const string NakanabaLogo = "nakanaba-logo-white.png";

    private const string ResourcePrefix = "Mailing.Assets.";
    private static readonly Assembly ResourceAssembly = typeof(MailAssets).Assembly;
    private static readonly string[] All = [NayubaIcon, NakanabaLogo];

    /// <summary>Referencia para un <c>src</c> de la plantilla.</summary>
    /// <param name="asset">Nombre de la imagen.</param>
    /// <returns>El texto resultante.</returns>
    public static string Cid(string asset) => "cid:" + asset;

    /// <summary>Incrusta las imágenes que el HTML referencia con <c>cid:</c>.</summary>
    /// <param name="builder">Constructor de la aplicación.</param>
    /// <param name="html">Contenido HTML.</param>
    public static void AddReferenced(BodyBuilder builder, string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return;
        }

        foreach (var asset in All)
        {
            if (!html.Contains(Cid(asset), StringComparison.Ordinal))
            {
                continue;
            }

            using var stream = ResourceAssembly.GetManifestResourceStream(ResourcePrefix + asset)
                               ?? throw new FileNotFoundException(ErrorMessages.Format(ErrorMessages.NoExisteLaImagenDeCorreo, asset), asset);
            var resource = builder.LinkedResources.Add(asset, stream, new ContentType("image", "png"));
            resource.ContentId = asset;
        }
    }
}
