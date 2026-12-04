using System.ComponentModel.DataAnnotations;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Campo de formulario completo en una línea: etiqueta (con marca de obligatorio u «(opcional)»), el control que va
/// dentro, la ayuda y el mensaje de validación, con <c>aria-describedby</c> y <c>aria-invalid</c> ya enlazados.
/// <code>
/// &lt;form-field asp-for="Input.Phone" hint="Celular 3xx o fijo 60x." optional&gt;
///     &lt;input asp-for="Input.Phone" class="input" type="tel" /&gt;
/// &lt;/form-field&gt;
/// </code>
/// Atributos: <c>full</c> (ocupa las dos columnas de .form-grid), <c>optional</c>, <c>label</c> (texto propio),
/// <c>optional-text</c> (por defecto «opcional»).
/// </summary>
/// <param name="generator">Dependencia <see cref="IHtmlGenerator"/>.</param>
[HtmlTargetElement("form-field", Attributes = "asp-for")]
public sealed class FormFieldTagHelper(IHtmlGenerator generator) : TagHelper
{
    private readonly IHtmlGenerator _generator = generator ?? throw new ArgumentNullException(nameof(generator));

    internal const string ItemKey = "form-field";

    /// <summary>Propiedad del modelo asociada.</summary>
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    /// <summary>Ayuda del campo.</summary>
    public string? Hint { get; set; }

    /// <summary>Etiqueta.</summary>
    public string? Label { get; set; }

    /// <summary>Si ocupa todo el ancho.</summary>
    public bool Full { get; set; }

    /// <summary>Si el campo es opcional.</summary>
    public bool Optional { get; set; }

    /// <summary>Texto que indica que es opcional.</summary>
    [HtmlAttributeName("optional-text")]
    public string OptionalText { get; set; } = "opcional";

    /// <summary>Contexto de la vista.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var fullName = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        var id = TagBuilder.CreateSanitizedId(fullName, "_");
        var hintId = string.IsNullOrWhiteSpace(Hint) ? null : $"{id}-hint";
        var hasError = ViewContext.ViewData.ModelState.TryGetValue(fullName, out var entry) && entry.Errors.Count > 0;
        context.Items[ItemKey] = new FormFieldInfo(hintId, hasError);

        var content = await output.GetChildContentAsync();

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        var css = output.Attributes.TryGetAttribute("class", out var existing) ? $" {existing.Value}" : string.Empty;
        output.Attributes.SetAttribute("class", $"field{(Full ? " field-full" : string.Empty)}{css}");

        var text = Label ?? For.Metadata.DisplayName ?? For.Metadata.PropertyName ?? For.Name;
        var required = !Optional && For.Metadata.ValidatorMetadata.OfType<RequiredAttribute>().Any();
        var encoder = HtmlEncoder.Default;
        output.PreContent.AppendHtml($"<label for=\"{encoder.Encode(id)}\" class=\"label\">{encoder.Encode(text)}");
        if (required)
        {
            output.PreContent.AppendHtml("<span class=\"required-mark\" aria-hidden=\"true\">*</span><span class=\"sr-only\"> (obligatorio)</span>");
        }
        else if (Optional)
        {
            output.PreContent.AppendHtml($" <span class=\"label-optional\">({encoder.Encode(OptionalText)})</span>");
        }

        output.PreContent.AppendHtml("</label>");
        output.Content.SetHtmlContent(content);

        if (hintId is not null)
        {
            output.PostContent.AppendHtml($"<p id=\"{hintId}\" class=\"hint\">{encoder.Encode(Hint!)}</p>");
        }

        var validation = _generator.GenerateValidationMessage(ViewContext, For.ModelExplorer, For.Name, message: null, tag: "span", htmlAttributes: new { @class = "input-error" });
        if (validation is not null)
        {
            output.PostContent.AppendHtml(validation);
        }
    }
}

internal sealed record FormFieldInfo(string? HintId, bool HasError);

/// <summary>
/// Dentro de <c>&lt;form-field&gt;</c>, enlaza el control con su ayuda (<c>aria-describedby</c>) y marca el error
/// (<c>aria-invalid</c>), conservando cualquier <c>aria-describedby</c> que ya tenga.
/// </summary>
[HtmlTargetElement("input", Attributes = "asp-for", ParentTag = "form-field")]
[HtmlTargetElement("select", Attributes = "asp-for", ParentTag = "form-field")]
[HtmlTargetElement("textarea", Attributes = "asp-for", ParentTag = "form-field")]
public sealed class FormFieldControlTagHelper : TagHelper
{
    /// <inheritdoc />
    public override int Order => 100;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!context.Items.TryGetValue(FormFieldTagHelper.ItemKey, out var value) || value is not FormFieldInfo info)
        {
            return;
        }

        if (info.HintId is not null)
        {
            var current = output.Attributes.TryGetAttribute("aria-describedby", out var described) ? described.Value?.ToString() : null;
            if (current is null || !current.Split(' ').Contains(info.HintId))
            {
                output.Attributes.SetAttribute("aria-describedby", string.IsNullOrWhiteSpace(current) ? info.HintId : $"{current} {info.HintId}");
            }
        }

        if (info.HasError)
        {
            output.Attributes.SetAttribute("aria-invalid", "true");
        }
    }
}
