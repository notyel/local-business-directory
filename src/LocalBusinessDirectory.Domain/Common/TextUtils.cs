using System.Globalization;
using System.Text;

namespace LocalBusinessDirectory.Domain.Common;

/// <summary>Utilidades de texto.</summary>
public static class TextUtils
{
    /// <summary>Elimina tildes y diacríticos ("Bogotá" → "Bogota", "ñ" → "n").</summary>
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string RemoveDiacritics(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Forma normalizada para comparaciones: minúsculas, sin tildes, solo letras/dígitos y un espacio.</summary>
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string NormalizeForComparison(string value)
    {
        var plain = RemoveDiacritics(value).ToLowerInvariant();
        var builder = new StringBuilder(plain.Length);
        var lastWasSpace = true;
        foreach (var c in plain)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
                lastWasSpace = false;
            }
            else if (!lastWasSpace)
            {
                builder.Append(' ');
                lastWasSpace = true;
            }
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Genera un slug URL-amigable ("Panadería La Espiga" → "panaderia-la-espiga").</summary>
    /// <param name="value">Valor.</param>
    /// <param name="maxLength">Longitud máxima.</param>
    /// <returns>El texto resultante.</returns>
    public static string Slugify(string value, int maxLength = 80)
    {
        var normalized = NormalizeForComparison(value).Replace(' ', '-');
        if (normalized.Length > maxLength)
        {
            normalized = normalized[..maxLength].TrimEnd('-');
        }

        return normalized.Length == 0 ? "n-a" : normalized;
    }

    /// <summary>Convierte "SAN JUAN DE URABÁ" en "San Juan de Urabá".</summary>
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string ToSpanishTitleCase(string value)
    {
        string[] lower = ["de", "del", "la", "las", "el", "los", "y", "e", "en"];
        var words = value.Trim().ToLower(new CultureInfo("es-CO"))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            if (i > 0 && lower.Contains(word))
            {
                continue;
            }

            words[i] = CapitalizeSegments(word);
        }

        return string.Join(' ', words);
    }

    private static string CapitalizeSegments(string word)
    {
        var chars = word.ToCharArray();
        var capitalizeNext = true;
        for (var i = 0; i < chars.Length; i++)
        {
            if (capitalizeNext && char.IsLetter(chars[i]))
            {
                chars[i] = char.ToUpper(chars[i], new CultureInfo("es-CO"));
                capitalizeNext = false;
            }
            else if (chars[i] is '-' or '(' or '.')
            {
                capitalizeNext = true;
            }
        }

        return new string(chars);
    }
}
