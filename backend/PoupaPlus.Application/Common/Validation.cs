namespace PoupaPlus.Application.Common;

public sealed record ValidationFailure(string Field, string Code, string Message);

public sealed record ValidationResult(IReadOnlyCollection<ValidationFailure> Failures)
{
    public static readonly ValidationResult Valid = new([]);

    public bool IsValid => Failures.Count == 0;
}

public interface IValidator<in T>
{
    ValidationResult Validate(T instance);
}
