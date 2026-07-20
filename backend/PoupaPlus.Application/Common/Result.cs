namespace PoupaPlus.Application.Common;

public class Result
{
    protected Result(bool isSuccess, ApplicationError error)
    {
        if (isSuccess == (error != ApplicationError.None))
        {
            throw new ArgumentException("A successful result cannot contain an error and a failed result must contain one.", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public ApplicationError Error { get; }

    public static Result Success() => new(true, ApplicationError.None);

    public static Result Failure(ApplicationError error) => new(false, error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, bool isSuccess, ApplicationError error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public static Result<T> Success(T value) => new(value, true, ApplicationError.None);

    public new static Result<T> Failure(ApplicationError error) => new(default, false, error);
}
