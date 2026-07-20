using PoupaPlus.Application.Abstractions;

namespace PoupaPlus.Tests.TestDoubles;

internal sealed class CurrentUserStub(Guid userId) : ICurrentUser
{
    public bool IsAuthenticated => true;

    public Guid UserId { get; } = userId;
}
