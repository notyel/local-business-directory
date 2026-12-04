using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Marca de forma consistente los campos obligatorios en todos los formularios: si la propiedad de
/// <c>&lt;label asp-for&gt;</c> tiene <see cref="RequiredAttribute"/>, agrega un asterisco visible y el texto
/// "(obligatorio)" para lectores de pantalla. Se desactiva con <c>data-no-required-mark</c>.
/// </summary>
[HtmlTargetElement("label", Attributes = "asp-for")]
public sealed class RequiredLabelTagHelper : TagHelper
{
    // Después del LabelTagHelper nativo, que escribe el texto de la etiqueta.
    /// <inheritdoc />
    public override int Order => 100;

    /// <summary>Propiedad del modelo asociada.</summary>
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (output.Attributes.ContainsName("data-no-required-mark"))
        {
            output.Attributes.RemoveAll("data-no-required-mark");
            return;
        }

        var required = For.Metadata.ValidatorMetadata.OfType<RequiredAttribute>().Any();
        if (required)
        {
            output.PostContent.AppendHtml("<span class=\"required-mark\" aria-hidden=\"true\">*</span><span class=\"sr-only\"> (obligatorio)</span>");
        }
    }
}
