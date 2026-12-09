namespace MyTelegram.Domain.Aggregates.UserName;

[EnableAutoGeneration]
public class UserNameAggregate : SnapshotAggregateRoot<UserNameAggregate, UserNameId, UserNameSnapshot>
{
    private readonly UserNameState _state = new();
    public UserNameAggregate(UserNameId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void CreateUserName(Peer peer, string userName, int date)
    {
        if (IsActive)
        {
            if (_state.Peer == peer)
            {
                // Already registered for this peer (for example the migration ran twice)
                return;
            }

            RpcErrors.RpcErrors400.UsernameOccupied.ThrowRpcError();
        }

        Emit(new UserNameCreatedEvent(peer, userName, date));
    }

    /// <summary>
    /// Releases the username, only when it is still registered for <paramref name="ownerPeer"/>.
    /// Repeated or stale releases are ignored, so a name that was claimed by another peer in the meantime is kept.
    /// </summary>
    public void DeleteUserName(Peer ownerPeer)
    {
        if (!IsActive || !IsOwnedBy(ownerPeer))
        {
            return;
        }

        Emit(new UserNameDeletedEvent(_state.Peer ?? ownerPeer));
    }

    [DoNotInheritRequestCommand]
    public void UpdateUserName(RequestInfo requestInfo,
        Peer peer,
        string? userName,
        string? oldUserName
        )
    {
        var date = DateTime.UtcNow.ToTimestamp();
        if (string.IsNullOrEmpty(userName))
        {
            // Removing the username: this aggregate is the one of the old username, it must belong to the peer
            if (!IsActive || !IsOwnedBy(peer))
            {
                RpcErrors.RpcErrors400.UsernameNotModified.ThrowRpcError();
            }

            Emit(new UserNameChangedEvent(requestInfo, peer, userName, oldUserName, date));
            return;
        }

        if (userName.Length > MyTelegramConsts.UsernameMaxLength || userName.Length < MyTelegramConsts.UsernameMinLength)
        {
            RpcErrors.RpcErrors400.UsernameInvalid.ThrowRpcError();
        }

        if (IsActive)
        {
            RpcErrors.RpcErrors400.UsernameOccupied.ThrowRpcError();
        }

        Emit(new UserNameChangedEvent(requestInfo, peer, userName, oldUserName, date));
    }

    private bool IsActive => !IsNew && !_state.IsDeleted;

    // Legacy snapshots did not store the peer, treat them as owned by the caller
    private bool IsOwnedBy(Peer peer) => _state.Peer == null || _state.Peer == peer;

    protected override Task<UserNameSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new UserNameSnapshot(_state.UserName, _state.IsDeleted, _state.Peer));
    }
    protected override Task LoadSnapshotAsync(UserNameSnapshot snapshot,
        ISnapshotMetadata metadata,
        CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);
        return Task.CompletedTask;
    }
}
