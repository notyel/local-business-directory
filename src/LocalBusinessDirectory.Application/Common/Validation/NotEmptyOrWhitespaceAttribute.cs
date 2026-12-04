using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Resources;

namespace LocalBusinessDirectory.Application.Common.Validation;

/// <summary>Exige un texto con contenido: rechaza <c>null</c>, vacío y solo espacios.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NotEmptyOrWhitespaceAttribute : ValidationAttribute
{
    /// <summary>Crea el atributo con el mensaje de error predeterminado de los recursos.</summary>
    public NotEmptyOrWhitespaceAttribute() : base(() => ErrorMessages.ElValorNoPuedeEstarVacio)
    {
    }

    /// <inheritdoc />
    public override bool IsValid(object? value) => value is string text && !string.IsNullOrWhiteSpace(text);
}
