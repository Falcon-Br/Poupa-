namespace PoupaPlus.Application.Common;

public sealed record ApplicationError(string Code, string Message, ApplicationErrorType Type)
{
    public static readonly ApplicationError None = new(string.Empty, string.Empty, ApplicationErrorType.None);
}

public enum ApplicationErrorType
{
    None,
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    RateLimited,
    Unexpected
}
