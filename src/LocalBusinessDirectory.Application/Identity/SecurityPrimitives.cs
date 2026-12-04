using System.Security.Cryptography;
using System.Text;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>
/// Hash de contraseñas con <see cref="PasswordHasher{TUser}"/> (PBKDF2-HMAC-SHA512, salt aleatorio).
/// Solo se reutiliza el algoritmo probado de ASP.NET Core; no se usan tablas ni servicios de Identity.
/// </summary>
public interface IPasswordService
{
    /// <summary>Calcula el hash de una contraseña.</summary>
    /// <param name="user">Usuario.</param>
    /// <param name="password">Contraseña.</param>
    /// <returns>El texto resultante.</returns>
    string Hash(User user, string password);

    /// <summary>Verifica una contraseña.</summary>
    /// <param name="user">Usuario.</param>
    /// <param name="hash">Hash.</param>
    /// <param name="password">Contraseña.</param>
    /// <returns>Los datos solicitados (<see cref="PasswordCheck"/>).</returns>
    PasswordCheck Verify(User user, string hash, string password);

    /// <summary>Ejecuta un hash ficticio para igualar tiempos cuando el usuario no existe.</summary>
    /// <param name="password">Contraseña.</param>
    void SimulateVerification(string password);
}

/// <summary>Resultado de verificar una contraseña.</summary>
public enum PasswordCheck
{
    /// <summary>Incorrecta.</summary>
    Failed = 0,

    /// <summary>Correcta.</summary>
    Success = 1,

    /// <summary>Correcta, pero conviene recalcular el hash.</summary>
    SuccessRehashNeeded = 2
}

/// <summary>Implementación de <see cref="IPasswordService"/>.</summary>
public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher;
    private readonly string _dummyHash;

    /// <summary>Crea una instancia de <see cref="PasswordService"/>.</summary>
    /// <param name="options">Opciones.</param>
    public PasswordService(IOptions<SecurityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _hasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = options.Value.PasswordHashIterations
        }));
        _dummyHash = _hasher.HashPassword(new User(), Guid.NewGuid().ToString());
    }

    /// <inheritdoc />
    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    /// <inheritdoc />
    public PasswordCheck Verify(User user, string hash, string password) =>
        _hasher.VerifyHashedPassword(user, hash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed
        };

    /// <inheritdoc />
    public void SimulateVerification(string password) => _hasher.VerifyHashedPassword(new User(), _dummyHash, password);
}

/// <summary>Reglas que debe cumplir una contraseña.</summary>
public static class PasswordPolicy
{
    /// <summary>Longitud mínima.</summary>
    public const int MinLength = 10;

    /// <summary>Longitud máxima.</summary>
    public const int MaxLength = 128;

    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "1234567890", "12345678910", "123456789a", "0123456789", "1122334455", "1234554321", "9876543210",
        "qwertyuiop", "asdfghjkl1", "password12", "password123", "passw0rd12", "contraseña", "contrasena",
        "contrasena1", "contraseña1", "contraseña123", "contrasena123", "colombia123", "colombia2024",
        "colombia2025", "colombia2026", "iloveyou12", "abcdefghij", "abc1234567", "aaaaaaaaaa", "1111111111",
        "0000000000", "administrador", "admin12345", "bienvenido", "bienvenido1", "qwerty1234", "qwerty12345",
        "superman12", "football12", "futbol1234", "teamo12345", "millonarios", "nacional123", "america1234",
        "password1!", "changeme123", "welcome123", "letmein1234", "monkey12345", "dragon12345"
    };

    /// <summary>Comprueba las reglas de la contraseña.</summary>
    /// <param name="password">Contraseña.</param>
    /// <param name="email">Correo electrónico.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static IReadOnlyList<string> Validate(string? password, string? email)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password))
        {
            errors.Add(ErrorMessages.IngresaUnaContrasena);
            return errors;
        }

        if (password.Length < MinLength)
        {
            errors.Add(ErrorMessages.Format(ErrorMessages.LaContrasenaDebeTenerAlMenosCaracteres, MinLength));
        }

        if (password.Length > MaxLength)
        {
            errors.Add(ErrorMessages.Format(ErrorMessages.LaContrasenaNoPuedeSuperarCaracteres, MaxLength));
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            (string.Equals(password, email.Trim(), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(password, email.Split('@')[0], StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add(ErrorMessages.LaContrasenaNoPuedeSerIgualATu);
        }

        if (CommonPasswords.Contains(password) || password.Distinct().Count() <= 2)
        {
            errors.Add(ErrorMessages.EstaContrasenaEsDemasiadoComunEligeOtra);
        }

        return errors;
    }
}

/// <summary>Generación de tokens de un solo uso; solo se almacena su hash SHA-256.</summary>
public static class SecureTokens
{
    /// <summary>Genera un token aleatorio.</summary>
    /// <returns>El texto resultante.</returns>
    public static string Generate() => Base64Url(RandomNumberGenerator.GetBytes(32));

    /// <summary>Calcula el hash de un token.</summary>
    /// <param name="token">Token.</param>
    /// <returns>El texto resultante.</returns>
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>
/// Caché breve de validación de sesiones. Cada usuario tiene una "generación": al revocar sesiones,
/// cambiar roles o verificar el correo se incrementa y las entradas previas quedan invalidadas.
/// </summary>
public interface ISessionCache
{
    /// <summary>Busca una sesión guardada.</summary>
    /// <param name="sessionId">Identificador de la sesión.</param>
    /// <param name="principal">Identidad del usuario.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    bool TryGet(Guid sessionId, out SessionPrincipal? principal);

    /// <summary>Guarda una sesión.</summary>
    /// <param name="principal">Identidad del usuario.</param>
    void Set(SessionPrincipal principal);

    /// <summary>Descarta las sesiones guardadas de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    void InvalidateUser(Guid userId);
}

/// <summary>Implementación de <see cref="ISessionCache"/>.</summary>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
/// <param name="options">Opciones.</param>
public sealed class SessionCache(IMemoryCache cache, IOptions<SecurityOptions> options) : ISessionCache
{
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly IOptions<SecurityOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    private sealed record Entry(SessionPrincipal Principal, long Generation);

    /// <inheritdoc />
    public bool TryGet(Guid sessionId, out SessionPrincipal? principal)
    {
        principal = null;
        if (!_cache.TryGetValue(SessionKey(sessionId), out Entry? entry) || entry is null)
        {
            return false;
        }

        if (entry.Generation != Generation(entry.Principal.UserId))
        {
            _cache.Remove(SessionKey(sessionId));
            return false;
        }

        principal = entry.Principal;
        return true;
    }

    /// <inheritdoc />
    public void Set(SessionPrincipal principal) =>
        _cache.Set(SessionKey(principal.SessionId), new Entry(principal, Generation(principal.UserId)),
            TimeSpan.FromSeconds(_options.Value.SessionValidationCacheSeconds));

    /// <inheritdoc />
    public void InvalidateUser(Guid userId) =>
        _cache.Set(GenerationKey(userId), Generation(userId) + 1, TimeSpan.FromHours(2));

    private long Generation(Guid userId) => _cache.TryGetValue(GenerationKey(userId), out long gen) ? gen : 0;

    private static string SessionKey(Guid id) => $"session:{id:N}";

    private static string GenerationKey(Guid id) => $"session-gen:{id:N}";
}
