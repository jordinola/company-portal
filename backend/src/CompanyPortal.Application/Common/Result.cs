namespace CompanyPortal.Application.Common;

/// <summary>Either a value, or validation errors keyed by field name.</summary>
public sealed class Result<T>
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors = new Dictionary<string, string[]>();

    private readonly T? _value;

    private Result(T? value, IReadOnlyDictionary<string, string[]> errors, bool isSuccess)
    {
        _value = value;
        Errors = errors;
        IsSuccess = isSuccess;
    }

    public bool IsSuccess { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

#pragma warning disable CA1000 // Factory methods read best on the type itself.
    public static Result<T> Success(T value) => new(value, NoErrors, isSuccess: true);

    public static Result<T> Failure(IReadOnlyDictionary<string, string[]> errors) =>
        new(default, errors, isSuccess: false);
#pragma warning restore CA1000
}
