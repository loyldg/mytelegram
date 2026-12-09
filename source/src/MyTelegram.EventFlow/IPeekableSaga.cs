namespace MyTelegram.EventFlow;

/// <summary>
/// Exposes pending command type names queued on a saga prior to command publication,
/// without requiring modifications to the upstream EventFlow <c>AggregateSaga</c>.
/// </summary>
public interface IPeekableSaga
{
    IReadOnlyList<string> PeekPendingCommandTypes();
}
