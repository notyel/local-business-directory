using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Agrega el token antifalsificación a todo formulario POST dirigido al propio sitio, incluso cuando el
/// atributo <c>action</c> es explícito (caso en el que el FormTagHelper nativo no lo agrega).
/// </summary>
/// <param name="antiforgery">Dependencia <see cref="IAntiforgery"/>.</param>
[HtmlTargetElement("form", Attributes = "method")]
public sealed class AntiforgeryFormTagHelper(IAntiforgery antiforgery) : TagHelper
{
    private readonly IAntiforgery _antiforgery = antiforgery ?? throw new ArgumentNullException(nameof(antiforgery));

    /// <inheritdoc />
    public override int Order => int.MaxValue;

    /// <summary>Contexto de la vista.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var method = output.Attributes["method"]?.Value?.ToString();
        if (!string.Equals(method, "post", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var action = output.Attributes["action"]?.Value?.ToString();
        var isLocal = string.IsNullOrEmpty(action) || (action.StartsWith('/') && !action.StartsWith("//", StringComparison.Ordinal));
        if (!isLocal || output.PostContent.GetContent().Contains("__RequestVerificationToken", StringComparison.Ordinal))
        {
            return;
        }

        var tokens = _antiforgery.GetAndStoreTokens(ViewContext.HttpContext);
        var input = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
        input.Attributes["name"] = tokens.FormFieldName;
        input.Attributes["type"] = "hidden";
        input.Attributes["value"] = tokens.RequestToken;
        output.PostContent.AppendHtml(input);
    }
}
