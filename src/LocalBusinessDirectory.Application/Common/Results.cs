namespace LocalBusinessDirectory.Application.Common;

public sealed record Error(string Field, string Message);

public enum ResultStatus
{
    Ok = 0,
    Invalid = 1,
    NotFound = 2,
    Forbidden = 3
}

public class Result
{
    private static readonly Result OkResult = new(ResultStatus.Ok, []);

    protected Result(ResultStatus status, IReadOnlyList<Error> errors)
    {
        Status = status;
        Errors = errors;
    }

    public ResultStatus Status { get; }
    public IReadOnlyList<Error> Errors { get; }
    public bool Succeeded => Status == ResultStatus.Ok;
    public string FirstError => Errors.Count > 0 ? Errors[0].Message : string.Empty;

    public static Result Success() => OkResult;
    public static Result Invalid(string message, string field = "") => new(ResultStatus.Invalid, [new Error(field, message)]);
    public static Result Invalid(IEnumerable<Error> errors) => new(ResultStatus.Invalid, errors.ToList());
    public static Result NotFound(string message = "No encontrado.") => new(ResultStatus.NotFound, [new Error(string.Empty, message)]);
    public static Result Forbidden(string message = "No tienes permiso para realizar esta acción.") => new(ResultStatus.Forbidden, [new Error(string.Empty, message)]);

    public static Result<T> Success<T>(T value) => Result<T>.Ok(value);
}

public sealed class Result<T> : Result
{
    private Result(ResultStatus status, IReadOnlyList<Error> errors, T? value) : base(status, errors) => Value = value;

    public T? Value { get; }

    public static Result<T> Ok(T value) => new(ResultStatus.Ok, [], value);

    public static Result<T> From(Result failure) => new(failure.Status, failure.Errors, default);

    public static new Result<T> Invalid(string message, string field = "") => new(ResultStatus.Invalid, [new Error(field, message)], default);

    public static new Result<T> Invalid(IEnumerable<Error> errors) => new(ResultStatus.Invalid, errors.ToList(), default);

    public static new Result<T> NotFound(string message = "No encontrado.") => new(ResultStatus.NotFound, [new Error(string.Empty, message)], default);

    public static new Result<T> Forbidden(string message = "No tienes permiso para realizar esta acción.") => new(ResultStatus.Forbidden, [new Error(string.Empty, message)], default);
}

/// <summary>Acumulador de errores de validación por campo.</summary>
public sealed class ValidationErrors
{
    private readonly List<Error> _errors = [];

    public bool HasErrors => _errors.Count > 0;

    public IReadOnlyList<Error> Items => _errors;

    public void Add(string field, string message) => _errors.Add(new Error(field, message));

    public void AddIf(bool condition, string field, string message)
    {
        if (condition)
        {
            Add(field, message);
        }
    }

    public Result ToResult() => HasErrors ? Result.Invalid(_errors) : Result.Success();
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public static PagedResult<T> Empty(int page, int pageSize) => new([], page, pageSize, 0);
}

public static class Paging
{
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
