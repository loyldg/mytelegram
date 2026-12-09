namespace MyTelegram.Messenger.Services.Impl;

public sealed class UpdateDifferenceService(
    IUpdateLogService updateLogService,
    IUpdateLogStore updateLogStore,
    IIdFloorProvider idFloorProvider,
    IIdGenerator idGenerator,
    IOptions<UpdateLogOptions> options,
    ILogger<UpdateDifferenceService> logger,
    TimeProvider? timeProvider = null) : IUpdateDifferenceService
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task<int> GetUserPtsAsync(long userId, CancellationToken cancellationToken = default)
    {
        var box = UpdateBoxKey.ForPts(userId);
        var state = await updateLogService.GetCommittedStateAsync(box, cancellationToken);

        return state?.CommittedPts ?? await GetFloorPtsAsync(box, cancellationToken);
    }

    public async Task<int> GetUserQtsAsync(long userId, CancellationToken cancellationToken = default)
    {
        var box = UpdateBoxKey.ForQts(userId);
        var state = await updateLogService.GetCommittedStateAsync(box, cancellationToken);

        return state?.CommittedPts ?? await GetFloorPtsAsync(box, cancellationToken);
    }

    public async Task<int> GetUserSeqAsync(long userId, CancellationToken cancellationToken = default)
    {
        var state = await updateLogService.GetCommittedStateAsync(UpdateBoxKey.ForSeq(userId), cancellationToken);

        return state?.CommittedPts ?? MyTelegramConsts.InitialSeq;
    }

    public async Task<UpdateDifference> GetUserDifferenceAsync(UserDifferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var difference = await GetUserPtsDifferenceAsync(request, cancellationToken);
        var seqState = await updateLogService.GetCommittedStateAsync(UpdateBoxKey.ForSeq(request.UserId), cancellationToken);
        var seq = seqState?.CommittedPts ?? MyTelegramConsts.InitialSeq;
        if (difference.Kind == UpdateDifferenceKind.TooLong)
        {
            return difference with { StateSeq = seq };
        }

        var kind = difference.Kind;
        List<IUpdate>? otherUpdates = null;
        List<long>? users = null;
        List<long>? chats = null;
        List<IEncryptedMessage>? newEncryptedMessages = null;
        var stateQts = Math.Max(request.Qts, 0);

        if (request.Qts >= 0)
        {
            var qtsResult = await GetUserQtsDifferenceAsync(request, cancellationToken);
            stateQts = qtsResult.StateQts;
            if (qtsResult.NewEncryptedMessages.Count > 0)
            {
                newEncryptedMessages = qtsResult.NewEncryptedMessages;
            }

            if (qtsResult.OtherUpdates.Count > 0)
            {
                otherUpdates = [.. difference.OtherUpdates, .. qtsResult.OtherUpdates];
            }

            if (qtsResult.Users.Count > 0)
            {
                users = difference.Users.Concat(qtsResult.Users).Distinct().ToList();
            }

            if (qtsResult.Chats.Count > 0)
            {
                chats = difference.Chats.Concat(qtsResult.Chats).Distinct().ToList();
            }

            if (qtsResult.IsSlice)
            {
                kind = UpdateDifferenceKind.Slice;
            }
            else if (kind == UpdateDifferenceKind.Empty &&
                     (qtsResult.NewEncryptedMessages.Count > 0 || qtsResult.OtherUpdates.Count > 0 ||
                      stateQts > request.Qts))
            {
                kind = UpdateDifferenceKind.Difference;
            }
        }

        if (seqState != null)
        {
            var (seqEntries, discardedChatIds) = await GetSeqEntriesAsync(request, seqState, cancellationToken);
            if (seqEntries.Count > 0)
            {
                var seqUpdates = FilterSupersededSecretChatRequests(seqEntries.SelectMany(p => p.Updates!).ToList(),
                    discardedChatIds);
                if (seqUpdates.Count > 0)
                {
                    kind = kind == UpdateDifferenceKind.Empty ? UpdateDifferenceKind.Difference : kind;
                    otherUpdates = [.. (otherUpdates ?? difference.OtherUpdates), .. seqUpdates];
                    users = (users ?? difference.Users).Concat(seqEntries.SelectMany(p => p.Users ?? [])).Distinct().ToList();
                    chats = (chats ?? difference.Chats).Concat(seqEntries.SelectMany(p => p.Chats ?? [])).Distinct().ToList();
                }
            }
        }

        return difference with
        {
            Kind = kind,
            OtherUpdates = otherUpdates ?? difference.OtherUpdates,
            Users = users ?? difference.Users,
            Chats = chats ?? difference.Chats,
            StateSeq = seq,
            StateQts = stateQts,
            NewEncryptedMessages = newEncryptedMessages
        };
    }

    private sealed record QtsDifferenceResult(
        int StateQts,
        bool IsSlice,
        List<IEncryptedMessage> NewEncryptedMessages,
        List<IUpdate> OtherUpdates,
        List<long> Users,
        List<long> Chats);

    private async Task<QtsDifferenceResult> GetUserQtsDifferenceAsync(UserDifferenceRequest request,
        CancellationToken cancellationToken)
    {
        var value = options.Value;
        var box = UpdateBoxKey.ForQts(request.UserId);
        var state = await updateLogService.GetCommittedStateAsync(box, cancellationToken);
        var horizon = state?.CommittedPts ?? await GetFloorPtsAsync(box, cancellationToken);

        if (request.Qts >= horizon)
        {
            return new QtsDifferenceResult(request.Qts, false, [], [], [], []);
        }

        var pageSize = Math.Clamp(request.QtsLimit ?? value.DifferencePageSize, 1, Math.Max(value.MaxDifferencePageSize, 1));
        var diff = await updateLogService.GetDifferenceAsync(box, request.Qts, pageSize, request.UserId,
            cancellationToken, request.PermAuthKeyId);
        if (diff.IsTooLong)
        {
            return new QtsDifferenceResult(diff.StatePts, false, [], [], [], []);
        }

        var encryptedMessages = new List<IEncryptedMessage>();
        var otherUpdates = new List<IUpdate>();
        var users = new List<long>();
        var chats = new List<long>();
        foreach (var entry in diff.Entries)
        {
            foreach (var update in entry.Updates!)
            {
                if (update is TUpdateNewEncryptedMessage encrypted)
                {
                    encryptedMessages.Add(encrypted.Message);
                }
                else
                {
                    otherUpdates.Add(update);
                }
            }

            users.AddRange(entry.Users ?? []);
            chats.AddRange(entry.Chats ?? []);
        }

        return new QtsDifferenceResult(diff.StatePts, diff.IsSlice, encryptedMessages, otherUpdates, users, chats);
    }

    /// <summary>
    /// The account state updates written after the client date (with a margin). getDifference has no seq parameter,
    /// so the date is all there is; the updates can be applied again, sending some twice is harmless (except a secret
    /// chat request, see <see cref="FilterSupersededSecretChatRequests"/>).
    /// Every page of a sliced difference has them: the date of the intermediate state may be later than they are.
    /// </summary>
    /// <returns>
    /// The entries visible to the device, and the secret chats discarded by any entry of the batch, including the ones
    /// hidden from the device (the discard sent to the other devices when this device accepted the chat).
    /// </returns>
    private async Task<(List<UpdateLogEntry> Entries, HashSet<int>? DiscardedChatIds)> GetSeqEntriesAsync(
        UserDifferenceRequest request, UpdateBoxState seqState, CancellationToken cancellationToken)
    {
        var value = options.Value;
        // A client filling a pts gap (TDLib) uses int.MaxValue as date, it only wants the missing pts
        if (request.Date == int.MaxValue || seqState.CommittedPts <= seqState.FloorPts)
        {
            return ([], null);
        }

        var limit = Math.Max(value.SeqDifferenceLimit, 1);
        var fromSeq = Math.Max(seqState.FloorPts, seqState.CommittedPts - limit);
        var minDate = (long)request.Date - (long)value.SeqDifferenceDateMargin.TotalSeconds;
        var entries = (await updateLogStore.GetEntriesAsync(seqState.Box, fromSeq, limit, cancellationToken))
            .Where(p => p.Type == UpdateLogEntryType.Updates &&
                        p.Pts <= seqState.CommittedPts &&
                        p.Updates is { Count: > 0 } &&
                        p.Date >= minDate &&
                        (p.OnlyVisibleToUserId == null || p.OnlyVisibleToUserId == request.UserId))
            .OrderBy(p => p.Pts)
            .ToList();

        var discardedChatIds = GetDiscardedSecretChatIds(entries.SelectMany(p => p.Updates!));
        var visibleEntries = entries
            .Where(p => (p.OnlyVisibleToAuthKeyId == null || p.OnlyVisibleToAuthKeyId == request.PermAuthKeyId) &&
                        (p.ExcludeAuthKeyId == null || p.ExcludeAuthKeyId != request.PermAuthKeyId))
            .ToList();

        return (visibleEntries, discardedChatIds);
    }

    private static HashSet<int>? GetDiscardedSecretChatIds(IEnumerable<IUpdate> updates)
    {
        HashSet<int>? discardedChatIds = null;
        foreach (var update in updates)
        {
            if (update is TUpdateEncryption { Chat: TEncryptedChatDiscarded discarded })
            {
                discardedChatIds ??= [];
                discardedChatIds.Add(discarded.Id);
            }
        }

        return discardedChatIds;
    }

    /// <summary>
    /// Drops an encryptedChatRequested update when the chat was discarded later in the same batch. A request is never
    /// replayed once the chat was accepted or discarded: Android replaces its accepted chat with the request
    /// (losing the key fingerprint), and a second offline device would try to accept the chat again.
    /// </summary>
    private static List<IUpdate> FilterSupersededSecretChatRequests(List<IUpdate> updates,
        HashSet<int>? discardedChatIds)
    {
        if (discardedChatIds == null)
        {
            return updates;
        }

        return updates
            .Where(u => u is not TUpdateEncryption { Chat: TEncryptedChatRequested requested } ||
                        !discardedChatIds.Contains(requested.Id))
            .ToList();
    }

    private async Task<UpdateDifference> GetUserPtsDifferenceAsync(UserDifferenceRequest request,
        CancellationToken cancellationToken)
    {
        var value = options.Value;
        var box = UpdateBoxKey.ForPts(request.UserId);
        var state = await updateLogService.GetCommittedStateAsync(box, cancellationToken);
        var horizon = state?.CommittedPts ?? await GetFloorPtsAsync(box, cancellationToken);
        var floorPts = state?.FloorPts ?? horizon;

        if (request.Pts > horizon)
        {
            // Only possible after the data was rolled back, the client keeps its state
            logger.ClientPtsAheadOfServer(request.UserId, request.Pts, horizon);
            return Empty(request.Pts);
        }

        var totalLimit = Math.Min(request.PtsTotalLimit ?? value.MaxPtsTotalLimit, value.MaxPtsTotalLimit);
        if (request.Pts < floorPts || horizon - request.Pts > totalLimit)
        {
            return await TooLongAsync(request, horizon, request.Pts < floorPts ? "floor" : "total_limit",
                cancellationToken);
        }

        if (request.Pts == horizon)
        {
            var channelUpdates = await GetChannelTooLongUpdatesAsync(request, cancellationToken);
            return channelUpdates.Count == 0
                ? Empty(request.Pts)
                : Create(UpdateDifferenceKind.Difference, horizon, [], channelUpdates,
                    chats: channelUpdates.Select(p => p.ChannelId).ToList());
        }

        var pageSize = Math.Clamp(request.PtsLimit ?? value.DifferencePageSize, 1, Math.Max(value.MaxDifferencePageSize, 1));
        var difference = await updateLogService.GetDifferenceAsync(box, request.Pts, pageSize, request.UserId,
            cancellationToken);
        if (difference.IsTooLong)
        {
            return await TooLongAsync(request, difference.StatePts, "retention", cancellationToken);
        }

        var newMessages = new List<IMessage>();
        var otherUpdates = new List<IUpdate>();
        var users = new List<long>();
        var chats = new List<long>();
        foreach (var entry in difference.Entries)
        {
            foreach (var update in entry.Updates!)
            {
                if (update is TUpdateNewMessage updateNewMessage)
                {
                    newMessages.Add(updateNewMessage.Message);
                }
                else
                {
                    otherUpdates.Add(update);
                }
            }

            users.AddRange(entry.Users ?? []);
            chats.AddRange(entry.Chats ?? []);
        }

        if (!difference.IsSlice)
        {
            // updateChannelTooLong only once, with the last part of the difference
            var channelUpdates = await GetChannelTooLongUpdatesAsync(request, cancellationToken);
            otherUpdates.AddRange(channelUpdates);
            chats.AddRange(channelUpdates.Select(p => p.ChannelId));
        }

        if (newMessages.Count == 0 && otherUpdates.Count == 0 && difference.StatePts == request.Pts)
        {
            return Empty(request.Pts);
        }

        return new UpdateDifference(difference.IsSlice ? UpdateDifferenceKind.Slice : UpdateDifferenceKind.Difference,
            difference.StatePts,
            newMessages,
            otherUpdates,
            users.Distinct().ToList(),
            chats.Distinct().ToList());
    }

    public async Task<UpdateDifference> GetChannelDifferenceAsync(ChannelDifferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var value = options.Value;
        var box = new UpdateBoxKey(UpdateBoxType.Channel, request.ChannelId);
        var state = await updateLogService.GetCommittedStateAsync(box, cancellationToken);
        var horizon = state?.CommittedPts ?? await GetFloorPtsAsync(box, cancellationToken);
        var floorPts = state?.FloorPts ?? horizon;
        
        if (request.Pts >= horizon)
        {
            return Empty(Math.Max(request.Pts, 0));
        }

        if (request.Pts < floorPts || horizon - request.Pts > value.ChannelDifferenceMaxPts)
        {
            UpdateLogMetrics.TooLong(UpdateBoxType.Channel, request.Pts < floorPts ? "floor" : "total_limit");
            return Create(UpdateDifferenceKind.TooLong, horizon, [], [], chats: [request.ChannelId]);
        }

        var pageSize = Math.Clamp(request.Limit, 1, Math.Max(value.MaxDifferencePageSize, 1));
        var difference = await updateLogService.GetDifferenceAsync(box, request.Pts, pageSize, request.UserId,
            cancellationToken);
        if (difference.IsTooLong)
        {
            UpdateLogMetrics.TooLong(UpdateBoxType.Channel, "retention");
            return Create(UpdateDifferenceKind.TooLong, difference.StatePts, [], [], chats: [request.ChannelId]);
        }

        var newMessages = new List<IMessage>();
        var otherUpdates = new List<IUpdate>();
        var users = new List<long>();
        var chats = new List<long> { request.ChannelId };
        var filter = request.Filter as TChannelMessagesFilter;
        var hasRanges = filter?.Ranges is { Count: > 0 };
        foreach (var entry in difference.Entries)
        {
            foreach (var update in entry.Updates!)
            {
                switch (update)
                {
                    case TUpdateNewChannelMessage updateNewChannelMessage:
                        if (filter?.ExcludeNewMessages == true)
                        {
                            break;
                        }

                        if (hasRanges && !IsInRanges(updateNewChannelMessage.Message.Id, filter!.Ranges))
                        {
                            break;
                        }

                        SetOut(updateNewChannelMessage.Message, request.UserId);
                        newMessages.Add(updateNewChannelMessage.Message);

                        break;
                    case TUpdateEditChannelMessage updateEditChannelMessage:
                        if (hasRanges && !IsInRanges(updateEditChannelMessage.Message.Id, filter!.Ranges))
                        {
                            break;
                        }

                        SetOut(updateEditChannelMessage.Message, request.UserId);
                        otherUpdates.Add(update);

                        break;
                    case TUpdateDeleteChannelMessages deleteChannelMessages when hasRanges:
                        var filteredDeleted = deleteChannelMessages.Messages
                            .Where(id => IsInRanges(id, filter!.Ranges))
                            .ToList();
                        if (filteredDeleted.Count > 0)
                        {
                            otherUpdates.Add(new TUpdateDeleteChannelMessages
                            {
                                ChannelId = deleteChannelMessages.ChannelId,
                                Messages = [.. filteredDeleted],
                                Pts = deleteChannelMessages.Pts,
                                PtsCount = deleteChannelMessages.PtsCount
                            });
                        }

                        break;
                    case TUpdatePinnedChannelMessages pinnedChannelMessages when hasRanges:
                        var filteredPinned = pinnedChannelMessages.Messages
                            .Where(id => IsInRanges(id, filter!.Ranges))
                            .ToList();
                        if (filteredPinned.Count > 0)
                        {
                            otherUpdates.Add(new TUpdatePinnedChannelMessages
                            {
                                Pinned = pinnedChannelMessages.Pinned,
                                ChannelId = pinnedChannelMessages.ChannelId,
                                Messages = [.. filteredPinned],
                                Pts = pinnedChannelMessages.Pts,
                                PtsCount = pinnedChannelMessages.PtsCount
                            });
                        }

                        break;
                    default:
                        otherUpdates.Add(update);
                        break;
                }
            }

            users.AddRange(entry.Users ?? []);
            chats.AddRange(entry.Chats ?? []);
        }

        // Hidden entries still move the pts, an empty page is a valid (non-final) difference
        if (newMessages.Count == 0 && otherUpdates.Count == 0 && !difference.IsSlice)
        {
            return Empty(difference.StatePts);
        }

        return new UpdateDifference(difference.IsSlice ? UpdateDifferenceKind.Slice : UpdateDifferenceKind.Difference,
            difference.StatePts,
            newMessages,
            otherUpdates,
            users.Distinct().ToList(),
            chats.Distinct().ToList());
    }

    private async Task<UpdateDifference> TooLongAsync(UserDifferenceRequest request, int horizon, string reason,
        CancellationToken cancellationToken)
    {
        UpdateLogMetrics.TooLong(UpdateBoxType.UserCommon, reason);
        if (request.SupportsTooLong)
        {
            return Create(UpdateDifferenceKind.TooLong, horizon, [], []);
        }

        // The client can not reset its state: move it to the horizon, the private chats are loaded again with
        // messages.getHistory and the channels are synchronized with updateChannelTooLong
        logger.DifferenceTooLongNotSupported(request.UserId, request.Pts, horizon);
        var channelUpdates = await GetChannelTooLongUpdatesAsync(request, cancellationToken);

        return Create(UpdateDifferenceKind.Difference, horizon, [], channelUpdates,
            chats: channelUpdates.Select(p => p.ChannelId).ToList());
    }

    private async Task<List<TUpdateChannelTooLong>> GetChannelTooLongUpdatesAsync(UserDifferenceRequest request,
        CancellationToken cancellationToken)
    {
        // A client filling a pts gap (TDLib) uses int.MaxValue as date, it only wants the missing pts
        if (request.Date == int.MaxValue || request.JoinedChannelIds.Count == 0)
        {
            return [];
        }

        var minCommitDate = request.Date - (int)options.Value.ChannelTooLongDateMargin.TotalSeconds;
        var boxes = request.JoinedChannelIds.Select(p => new UpdateBoxKey(UpdateBoxType.Channel, p)).ToList();
        var states = await updateLogService.GetCommittedStatesAsync(boxes, cancellationToken);

        // Clients skip the update when their channel pts is not lower
        return states
            .Where(p => p.LastCommitDate >= minCommitDate && p.CommittedPts > p.FloorPts)
            .Select(p => new TUpdateChannelTooLong { ChannelId = p.Box.OwnerId, Pts = p.CommittedPts })
            .ToList();
    }

    private async Task<int> GetFloorPtsAsync(UpdateBoxKey box, CancellationToken cancellationToken)
    {
        // The box does not exist before the first pts of its owner is allocated: its floor will be the current max
        var idType = box.CounterIdType ?? IdType.Pts;
        var floor = await idFloorProvider.GetFloorAsync(idType, box.OwnerId, cancellationToken);

        return (int)(floor + idGenerator.GetInitialId(idType));
    }

    private static bool IsInRanges(int messageId, IEnumerable<IMessageRange> ranges)
    {
        foreach (var range in ranges)
        {
            if (range is TMessageRange r && messageId >= r.MinId && messageId <= r.MaxId)
            {
                return true;
            }
        }

        return false;
    }

    private static void SetOut(IMessage message, long viewerUserId)
    {
        // Channel snapshots are stored as the members see them, the sender sees its own messages as outgoing
        switch (message)
        {
            case TMessage m:
                m.Out = m.FromId is TPeerUser fromUser && fromUser.UserId == viewerUserId;
                break;
            case TMessageService m:
                m.Out = m.FromId is TPeerUser fromServiceUser && fromServiceUser.UserId == viewerUserId;
                break;
        }
    }

    private static UpdateDifference Empty(int pts) => Create(UpdateDifferenceKind.Empty, pts, [], []);

    private static UpdateDifference Create(UpdateDifferenceKind kind, int pts, IReadOnlyList<IMessage> newMessages,
        IReadOnlyList<IUpdate> otherUpdates, IReadOnlyList<long>? users = null, IReadOnlyList<long>? chats = null)
    {
        return new UpdateDifference(kind, pts, newMessages, otherUpdates, users ?? [], chats ?? []);
    }
}
