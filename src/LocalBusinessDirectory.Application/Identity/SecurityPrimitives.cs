using System.Security.Cryptography;
using System.Text;
using LocalBusinessDirectory.Application.Common;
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
    string Hash(User user, string password);
    PasswordCheck Verify(User user, string hash, string password);

    /// <summary>Ejecuta un hash ficticio para igualar tiempos cuando el usuario no existe.</summary>
    void SimulateVerification(string password);
}

public enum PasswordCheck
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2
}

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher;
    private readonly string _dummyHash;

    public PasswordService(IOptions<SecurityOptions> options)
    {
        _hasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = options.Value.PasswordHashIterations
        }));
        _dummyHash = _hasher.HashPassword(new User(), Guid.NewGuid().ToString());
    }

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordCheck Verify(User user, string hash, string password) =>
        _hasher.VerifyHashedPassword(user, hash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed
        };

    public void SimulateVerification(string password) => _hasher.VerifyHashedPassword(new User(), _dummyHash, password);
}

public static class PasswordPolicy
{
    public const int MinLength = 10;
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

    public static IReadOnlyList<string> Validate(string? password, string? email)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Ingresa una contraseña.");
            return errors;
        }

        if (password.Length < MinLength)
        {
            errors.Add($"La contraseña debe tener al menos {MinLength} caracteres.");
        }

        if (password.Length > MaxLength)
        {
            errors.Add($"La contraseña no puede superar {MaxLength} caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            (string.Equals(password, email.Trim(), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(password, email.Split('@')[0], StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add("La contraseña no puede ser igual a tu correo.");
        }

        if (CommonPasswords.Contains(password) || password.Distinct().Count() <= 2)
        {
            errors.Add("Esta contraseña es demasiado común. Elige otra.");
        }

        return errors;
    }
}

/// <summary>Generación de tokens de un solo uso; solo se almacena su hash SHA-256.</summary>
public static class SecureTokens
{
    public static string Generate() => Base64Url(RandomNumberGenerator.GetBytes(32));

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
    bool TryGet(Guid sessionId, out SessionPrincipal? principal);
    void Set(SessionPrincipal principal);
    void InvalidateUser(Guid userId);
}

public sealed class SessionCache(IMemoryCache cache, IOptions<SecurityOptions> options) : ISessionCache
{
    private sealed record Entry(SessionPrincipal Principal, long Generation);

    public bool TryGet(Guid sessionId, out SessionPrincipal? principal)
    {
        principal = null;
        if (!cache.TryGetValue(SessionKey(sessionId), out Entry? entry) || entry is null)
        {
            return false;
        }

        if (entry.Generation != Generation(entry.Principal.UserId))
        {
            cache.Remove(SessionKey(sessionId));
            return false;
        }

        principal = entry.Principal;
        return true;
    }

    public void Set(SessionPrincipal principal) =>
        cache.Set(SessionKey(principal.SessionId), new Entry(principal, Generation(principal.UserId)),
            TimeSpan.FromSeconds(options.Value.SessionValidationCacheSeconds));

    public void InvalidateUser(Guid userId) =>
        cache.Set(GenerationKey(userId), Generation(userId) + 1, TimeSpan.FromHours(2));

    private long Generation(Guid userId) => cache.TryGetValue(GenerationKey(userId), out long gen) ? gen : 0;

    private static string SessionKey(Guid id) => $"session:{id:N}";

    private static string GenerationKey(Guid id) => $"session-gen:{id:N}";
}
