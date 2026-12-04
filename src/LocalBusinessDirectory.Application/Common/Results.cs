using LocalBusinessDirectory.Application.Resources;

namespace LocalBusinessDirectory.Application.Common;

/// <summary>Error de validación de un campo.</summary>
/// <param name="Field">Campo del formulario.</param>
/// <param name="Message">Mensaje.</param>
public sealed record Error(string Field, string Message);

/// <summary>Estado del resultado de un caso de uso.</summary>
public enum ResultStatus
{
    /// <summary>La operación terminó bien.</summary>
    Ok = 0,

    /// <summary>Los datos no son válidos.</summary>
    Invalid = 1,

    /// <summary>El recurso no existe.</summary>
    NotFound = 2,

    /// <summary>El usuario no tiene permiso.</summary>
    Forbidden = 3
}

/// <summary>Resultado de un caso de uso.</summary>
public class Result
{
    private static readonly Result OkResult = new(ResultStatus.Ok, []);

    /// <summary>Crea una instancia de <see cref="Result"/>.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="errors">Errores.</param>
    protected Result(ResultStatus status, IReadOnlyList<Error> errors)
    {
        Status = status;
        Errors = errors;
    }

    /// <summary>Estado.</summary>
    public ResultStatus Status { get; }

    /// <summary>Errores.</summary>
    public IReadOnlyList<Error> Errors { get; }

    /// <summary>Si la operación terminó bien.</summary>
    public bool Succeeded => Status == ResultStatus.Ok;

    /// <summary>Primer mensaje de error, o vacío.</summary>
    public string FirstError => Errors.Count > 0 ? Errors[0].Message : string.Empty;

    /// <summary>Crea un resultado correcto.</summary>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    public static Result Success() => OkResult;

    /// <summary>Crea un resultado con errores de validación.</summary>
    /// <param name="message">Mensaje.</param>
    /// <param name="field">Campo del formulario.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    public static Result Invalid(string message, string field = "") => new(ResultStatus.Invalid, [new Error(field, message)]);

    /// <summary>Crea un resultado con errores de validación.</summary>
    /// <param name="errors">Errores.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    public static Result Invalid(IEnumerable<Error> errors) => new(ResultStatus.Invalid, errors.ToList());

    /// <summary>Crea un resultado de recurso inexistente.</summary>
    /// <param name="message">Mensaje.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    public static Result NotFound(string? message = null) => new(ResultStatus.NotFound, [new Error(string.Empty, message ?? ErrorMessages.NoEncontrado)]);

    /// <summary>Crea un resultado sin permiso.</summary>
    /// <param name="message">Mensaje.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    public static Result Forbidden(string? message = null) => new(ResultStatus.Forbidden, [new Error(string.Empty, message ?? ErrorMessages.NoTienesPermisoParaRealizarEstaAccion)]);

    /// <summary>Crea un resultado correcto.</summary>
    /// <typeparam name="T">Tipo del elemento.</typeparam>
    /// <param name="value">Valor.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static Result<T> Success<T>(T value) => Result<T>.Ok(value);
}

/// <summary>Resultado de un caso de uso.</summary>
/// <typeparam name="T">Tipo del elemento.</typeparam>
public sealed class Result<T> : Result
{
    private Result(ResultStatus status, IReadOnlyList<Error> errors, T? value) : base(status, errors) => Value = value;

    /// <summary>Valor.</summary>
    public T? Value { get; }

    /// <summary>Crea un resultado correcto con su valor.</summary>
    /// <param name="value">Valor.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static Result<T> Ok(T value) => new(ResultStatus.Ok, [], value);

    /// <summary>Crea un resultado a partir de otro fallido.</summary>
    /// <param name="failure">Resultado fallido.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static Result<T> From(Result failure) => new(failure.Status, failure.Errors, default);

    /// <summary>Crea un resultado con errores de validación.</summary>
    /// <param name="message">Mensaje.</param>
    /// <param name="field">Campo del formulario.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static new Result<T> Invalid(string message, string field = "") => new(ResultStatus.Invalid, [new Error(field, message)], default);

    /// <summary>Crea un resultado con errores de validación.</summary>
    /// <param name="errors">Errores.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static new Result<T> Invalid(IEnumerable<Error> errors) => new(ResultStatus.Invalid, errors.ToList(), default);

    /// <summary>Crea un resultado de recurso inexistente.</summary>
    /// <param name="message">Mensaje.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static new Result<T> NotFound(string? message = null) => new(ResultStatus.NotFound, [new Error(string.Empty, message ?? ErrorMessages.NoEncontrado)], default);

    /// <summary>Crea un resultado sin permiso.</summary>
    /// <param name="message">Mensaje.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>T</c>).</returns>
    public static new Result<T> Forbidden(string? message = null) => new(ResultStatus.Forbidden, [new Error(string.Empty, message ?? ErrorMessages.NoTienesPermisoParaRealizarEstaAccion)], default);
}

/// <summary>Acumulador de errores de validación por campo.</summary>
public sealed class ValidationErrors
{
    private readonly List<Error> _errors = [];

    /// <summary>Si hay errores.</summary>
    public bool HasErrors => _errors.Count > 0;

    /// <summary>Elementos.</summary>
    public IReadOnlyList<Error> Items => _errors;

    /// <summary>Agrega un error.</summary>
    /// <param name="field">Campo del formulario.</param>
    /// <param name="message">Mensaje.</param>
    public void Add(string field, string message) => _errors.Add(new Error(field, message));

    /// <summary>Agrega un error si se cumple la condición.</summary>
    /// <param name="condition">Condición.</param>
    /// <param name="field">Campo del formulario.</param>
    /// <param name="message">Mensaje.</param>
    public void AddIf(bool condition, string field, string message)
    {
        if (condition)
        {
            Add(field, message);
        }
    }

    /// <summary>Convierte los errores en un resultado.</summary>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    public Result ToResult() => HasErrors ? Result.Invalid(_errors) : Result.Success();
}

/// <summary>Página de resultados.</summary>
/// <typeparam name="T">Tipo del elemento.</typeparam>
/// <param name="Items">Elementos.</param>
/// <param name="Page">Número de página.</param>
/// <param name="PageSize">Elementos por página.</param>
/// <param name="TotalCount">Total de elementos.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>Total de páginas.</summary>
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>Si hay página anterior.</summary>
    public bool HasPrevious => Page > 1;

    /// <summary>Si hay página siguiente.</summary>
    public bool HasNext => Page < TotalPages;

    /// <summary>Página sin resultados.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <returns>La página de resultados.</returns>
    public static PagedResult<T> Empty(int page, int pageSize) => new([], page, pageSize, 0);
}

/// <summary>Reglas de paginación.</summary>
public static class Paging
{
    /// <summary>Ajusta la página y el tamaño a los límites.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="defaultSize">Tamaño predeterminado.</param>
    /// <param name="maxSize">Tamaño máximo.</param>
    /// <returns>El valor calculado.</returns>
    public static (int Page, int PageSize) Normalize(int page, int pageSize, int defaultSize = 20, int maxSize = 50)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (page > 10_000)
        {
            page = 10_000;
        }

        if (pageSize < 1)
        {
            pageSize = defaultSize;
        }

        return (page, Math.Min(pageSize, maxSize));
    }
}
