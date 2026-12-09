namespace MyTelegram.EventFlow;

/// <summary>
/// Marks core message and financial sagas whose event streams must be persisted durably
/// (instead of in-memory only) and tracked in <c>saga_states</c> for crash recovery.
/// </summary>
public interface IDurableSaga
{
}
