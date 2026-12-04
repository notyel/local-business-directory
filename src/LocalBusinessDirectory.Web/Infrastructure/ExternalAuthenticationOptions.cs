using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Web.Resources;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Credenciales de los proveedores externos de inicio de sesión. Un proveedor sin identificador está desactivado.</summary>
public sealed class ExternalAuthenticationOptions : IValidatableObject
{
    /// <summary>Sección de configuración.</summary>
    public const string SectionName = "Authentication";

    /// <summary>Credenciales de Google.</summary>
    public OAuthClientOptions Google { get; set; } = new();

    /// <summary>Credenciales de Microsoft.</summary>
    public OAuthClientOptions Microsoft { get; set; } = new();

    /// <summary>Credenciales de Facebook.</summary>
    public FacebookClientOptions Facebook { get; set; } = new();

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        (string Name, string? Id, string? Secret)[] providers =
        [
            (nameof(Google), Google.ClientId, Google.ClientSecret),
            (nameof(Microsoft), Microsoft.ClientId, Microsoft.ClientSecret),
            (nameof(Facebook), Facebook.AppId, Facebook.AppSecret)
        ];
        return providers
            .Where(p => !string.IsNullOrEmpty(p.Id) && string.IsNullOrWhiteSpace(p.Secret))
            .Select(p => new ValidationResult(ErrorMessages.Format(ErrorMessages.FaltaElSecretoDelProveedor, p.Name), [p.Name]));
    }
}

/// <summary>Credenciales de un cliente OAuth.</summary>
public sealed class OAuthClientOptions
{
    /// <summary>Identificador del cliente; vacío desactiva el proveedor.</summary>
    public string? ClientId { get; set; }

    /// <summary>Secreto del cliente.</summary>
    public string? ClientSecret { get; set; }
}

/// <summary>Credenciales de la aplicación de Facebook.</summary>
public sealed class FacebookClientOptions
{
    /// <summary>Identificador de la aplicación; vacío desactiva el proveedor.</summary>
    public string? AppId { get; set; }

    /// <summary>Secreto de la aplicación.</summary>
    public string? AppSecret { get; set; }
}
