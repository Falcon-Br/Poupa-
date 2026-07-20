namespace PoupaPlus.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
