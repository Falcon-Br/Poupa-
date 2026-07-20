namespace PoupaPlus.Domain.Sync;

public sealed record SyncReceipt(
    Guid UserId,
    Guid QueueItemId,
    SyncReceiptStatus Status,
    string? Message,
    DateTimeOffset ProcessedAt);

public enum SyncReceiptStatus
{
    Synced,
    Failed,
    Conflict
}
