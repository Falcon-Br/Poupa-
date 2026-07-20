namespace PoupaPlus.Application.Persistence;

public interface IUnitOfWork
{
    Task<IUnitOfWorkSession> BeginAsync(CancellationToken cancellationToken = default);
}

public interface IUnitOfWorkSession : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
