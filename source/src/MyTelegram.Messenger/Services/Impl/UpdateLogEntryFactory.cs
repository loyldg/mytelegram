namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Builds the update log entries of pushed updates. The box of an entry is taken from the pts-consuming updates
/// themselves, not from the push target: channel updates belong to the channel box, the others to the box of the owner.
/// </summary>
public static class UpdateLogEntryFactory
{
    /// <summary>
    /// Redacts deleted message snapshots from an update log entry.
    /// Removes only deleted message updates from multi-message (album) entries and clears the snapshot
    /// completely when all referenced messages are deleted.
    /// </summary>
    public static (IList<IUpdate>? Updates, List<int>? SnapshotMessageIds, bool Changed) RedactEntryUpdates(
        IList<IUpdate>? updates,
        List<int>? snapshotMessageIds,
        HashSet<int> deletedIds)
    {
        if (snapshotMessageIds is not { Count: > 0 } || !snapshotMessageIds.Any(deletedIds.Contains))
        {
            return (updates, snapshotMessageIds, false);
        }

        if (snapshotMessageIds.All(deletedIds.Contains))
        {
            return (null, null, true);
        }

        var remainingIds = snapshotMessageIds.Where(id => !deletedIds.Contains(id)).ToList();
        if (updates == null)
        {
            return (null, remainingIds.Count > 0 ? remainingIds : null, true);
        }

        var remainingUpdates = new List<IUpdate>(updates.Count);
        foreach (var update in updates)
        {
            var msgId = TryGetSnapshotMessageId(update);
            if (msgId.HasValue && deletedIds.Contains(msgId.Value))
            {
                continue;
            }

            remainingUpdates.Add(update);
        }

        if (remainingIds.Count == 0 || (updates.Count > 0 && remainingUpdates.Count == 0))
        {
            return (null, null, true);
        }

        return (remainingUpdates, remainingIds, true);
    }

    private static int? TryGetSnapshotMessageId(IUpdate update) => update switch
    {
        TUpdateNewMessage { Message: { } m } => m.Id,
        TUpdateNewChannelMessage { Message: { } m } => m.Id,
        TUpdateEditMessage { Message: { } m } => m.Id,
        TUpdateEditChannelMessage { Message: { } m } => m.Id,
        TUpdateNewScheduledMessage { Message: { } m } => m.Id,
        TUpdateBotNewBusinessMessage { Message: { } m } => m.Id,
        TUpdateBotEditBusinessMessage { Message: { } m } => m.Id,
        _ => null
    };

    /// <param name="ownerPeerId">The peer the updates are saved for, only entries of its own box are created.</param>
    /// <param name="sourceEventId">The domain event that produced the updates, null when unknown.</param>
    public static IReadOnlyList<UpdateLogEntry> Create(long ownerPeerId,
        IUpdates updates,
        string? sourceEventId,
        long? onlyVisibleToUserId = null,
        IReadOnlyCollection<long>? users = null,
        IReadOnlyCollection<long>? chats = null,
        long? onlyVisibleToAuthKeyId = null)
    {
        IEnumerable<IUpdate> allUpdates;
        int date;
        var userIds = users?.ToList() ?? [];
        var chatIds = chats?.ToList() ?? [];
        // Pts consumed by an update that has no snapshot (the entry only covers its pts)
        (int Pts, int PtsCount)? ptsWithoutSnapshot = null;

        switch (updates)
        {
            case TUpdates tUpdates:
                allUpdates = tUpdates.Updates;
                date = tUpdates.Date;
                userIds.AddRange(tUpdates.Users.Select(p => p.Id));
                chatIds.AddRange(tUpdates.Chats.Select(p => p.Id));
                break;
            case TUpdatesCombined updatesCombined:
                allUpdates = updatesCombined.Updates;
                date = updatesCombined.Date;
                userIds.AddRange(updatesCombined.Users.Select(p => p.Id));
                chatIds.AddRange(updatesCombined.Chats.Select(p => p.Id));
                break;
            case TUpdateShort updateShort:
                allUpdates = [updateShort.Update];
                date = updateShort.Date;
                break;
            case TUpdateShortMessage updateShortMessage:
                allUpdates = [ToUpdateNewMessage(ownerPeerId, updateShortMessage)];
                date = updateShortMessage.Date;
                userIds.Add(updateShortMessage.UserId);
                break;
            case TUpdateShortChatMessage updateShortChatMessage:
                allUpdates = [];
                date = updateShortChatMessage.Date;
                ptsWithoutSnapshot = (updateShortChatMessage.Pts, updateShortChatMessage.PtsCount);
                break;
            case TUpdateShortSentMessage updateShortSentMessage:
                allUpdates = [];
                date = updateShortSentMessage.Date;
                ptsWithoutSnapshot = (updateShortSentMessage.Pts, updateShortSentMessage.PtsCount);
                break;
            default:
                return [];
        }

        var boxItems = new Dictionary<UpdateBoxKey, List<BoxUpdateItem>>();
        foreach (var update in allUpdates)
        {
            if (!TryGetPts(ownerPeerId, update, out var box, out var pts, out var ptsCount))
            {
                if (!TryGetQts(ownerPeerId, update, out box, out pts))
                {
                    continue;
                }

                ptsCount = 1;
            }

            if (!boxItems.TryGetValue(box, out var items))
            {
                items = [];
                boxItems[box] = items;
            }

            items.Add(new BoxUpdateItem(update, pts, ptsCount));
        }

        var distinctUsers = userIds.Count == 0 ? null : userIds.Distinct().ToList();
        var distinctChats = chatIds.Count == 0 ? null : chatIds.Distinct().ToList();
        var entries = new List<UpdateLogEntry>(boxItems.Count + (ptsWithoutSnapshot.HasValue ? 1 : 0));

        foreach (var (box, items) in boxItems)
        {
            // Channel updates pushed to a user (e.g. the other devices of the sender) are logged in the channel box
            if (box.OwnerId != ownerPeerId)
            {
                continue;
            }

            // Split non-contiguous pts ranges (e.g. concurrent inbox album items) into separate entries
            // so an entry never claims a foreign pts allocated in between.
            items.Sort(static (a, b) =>
            {
                var startComparison = a.PtsStart.CompareTo(b.PtsStart);
                return startComparison != 0 ? startComparison : a.Pts.CompareTo(b.Pts);
            });

            BoxUpdates? currentRun = null;
            foreach (var item in items)
            {
                if (currentRun != null && item.PtsStart != currentRun.Pts + 1)
                {
                    entries.Add(BuildEntry(box, currentRun, date, sourceEventId, distinctUsers, distinctChats,
                        onlyVisibleToUserId, onlyVisibleToAuthKeyId));
                    currentRun = null;
                }

                currentRun ??= new BoxUpdates();
                currentRun.Add(item.Update, item.Pts, item.PtsCount);
            }

            if (currentRun != null)
            {
                entries.Add(BuildEntry(box, currentRun, date, sourceEventId, distinctUsers, distinctChats,
                    onlyVisibleToUserId, onlyVisibleToAuthKeyId));
            }
        }

        if (ptsWithoutSnapshot is { PtsCount: > 0 } value)
        {
            var box = UpdateBoxKey.ForPts(ownerPeerId);
            var boxUpdates = new BoxUpdates { HasSnapshot = false };
            boxUpdates.Add(null, value.Pts, value.PtsCount);
            entries.Add(BuildEntry(box, boxUpdates, date, sourceEventId, distinctUsers, distinctChats,
                onlyVisibleToUserId, onlyVisibleToAuthKeyId));
        }

        return entries;
    }

    private static UpdateLogEntry BuildEntry(
        UpdateBoxKey box,
        BoxUpdates boxUpdates,
        int date,
        string? sourceEventId,
        List<long>? users,
        List<long>? chats,
        long? onlyVisibleToUserId,
        long? onlyVisibleToAuthKeyId)
    {
        return new UpdateLogEntry
        {
            Box = box,
            Pts = boxUpdates.Pts,
            PtsCount = boxUpdates.Pts - boxUpdates.PtsStart + 1,
            Date = date,
            Type = UpdateLogEntryType.Updates,
            SourceId = CreateSourceId(sourceEventId, box, boxUpdates.Pts),
            Layer = MyTelegramConsts.Layer,
            Updates = boxUpdates.HasSnapshot ? boxUpdates.Updates : null,
            Users = users,
            Chats = chats,
            SnapshotMessageIds = boxUpdates.MessageIds.Count == 0 ? null : boxUpdates.MessageIds,
            OnlyVisibleToUserId = onlyVisibleToUserId,
            OnlyVisibleToAuthKeyId = onlyVisibleToAuthKeyId
        };
    }

    /// <summary>
    /// The entry of the updates sequence (seq) of a user: the account state updates without pts, that can be applied
    /// again without harm. Its seq is allocated when it is written, <see cref="UpdateLogEntry.Pts"/> is 0 until then.
    /// </summary>
    /// <returns>Null when the updates have no such update or the owner is not a user.</returns>
    public static UpdateLogEntry? CreateSeqEntry(long ownerPeerId, IUpdates updates, string? sourceEventId,
        long? onlyVisibleToAuthKeyId = null, long? excludeAuthKeyId = null)
    {
        if (UpdateBoxKey.ForPts(ownerPeerId).Type != UpdateBoxType.UserCommon)
        {
            return null;
        }

        var (allUpdates, date, users, chats) = updates switch
        {
            TUpdates p => (p.Updates, p.Date, p.Users.Select(x => x.Id).ToList(), p.Chats.Select(x => x.Id).ToList()),
            TUpdatesCombined p => (p.Updates, p.Date, p.Users.Select(x => x.Id).ToList(), p.Chats.Select(x => x.Id).ToList()),
            TUpdateShort p => ((IList<IUpdate>)[p.Update], p.Date, [], []),
            _ => ((IList<IUpdate>)[], 0, (List<long>)[], (List<long>)[])
        };
        var seqUpdates = allUpdates.Where(p => IsSeqUpdate(ownerPeerId, p)).ToList();
        if (seqUpdates.Count == 0)
        {
            return null;
        }

        var box = UpdateBoxKey.ForSeq(ownerPeerId);
        return new UpdateLogEntry
        {
            Box = box,
            PtsCount = 1,
            Date = date,
            Type = UpdateLogEntryType.Updates,
            // Without the seq: a repeated delivery finds the entry and gets the same seq
            SourceId = sourceEventId == null ? null : $"{sourceEventId}:{box}",
            Layer = MyTelegramConsts.Layer,
            Updates = seqUpdates,
            Users = users.Count == 0 ? null : users.Distinct().ToList(),
            Chats = chats.Count == 0 ? null : chats.Distinct().ToList(),
            OnlyVisibleToAuthKeyId = onlyVisibleToAuthKeyId is not (null or 0) ? onlyVisibleToAuthKeyId : null,
            ExcludeAuthKeyId = excludeAuthKeyId is not (null or 0) ? excludeAuthKeyId : null
        };
    }

    /// <summary>
    /// Account state updates of the user without pts that are kept in the updates sequence, so a device that was offline
    /// gets them with updates.getDifference. Typing, online status, calls and broadcasts stay out of the sequence.
    /// </summary>
    public static bool IsSeqUpdate(long ownerUserId, IUpdate update)
    {
        return update switch
        {
            TUpdateDialogFilter or TUpdateDialogFilters or TUpdateDialogFilterOrder or TUpdateDialogPinned or
                TUpdatePinnedDialogs or TUpdateSavedDialogPinned or TUpdatePinnedSavedDialogs or TUpdateDialogUnreadMark or
                TUpdateNotifySettings or TUpdateDraftMessage or TUpdatePeerHistoryTTL or TUpdatePeerWallpaper or
                TUpdatePeerSettings or TUpdatePeerBlocked => true,
            TUpdatePrivacy or TUpdatePaidReactionPrivacy or TUpdateStoriesStealthMode => true,
            TUpdateRecentReactions or TUpdateRecentEmojiStatuses or TUpdateSavedReactionTags or
                TUpdateMoveStickerSetToTop or TUpdateStickerSets or TUpdateStickerSetsOrder or TUpdateNewStickerSet or
                TUpdateSavedGifs or TUpdateRecentStickers or TUpdateFavedStickers => true,
            TUpdateQuickReplies or TUpdateNewQuickReply or TUpdateDeleteQuickReply or TUpdateQuickReplyMessage or
                TUpdateDeleteQuickReplyMessages or TUpdateNewScheduledMessage or TUpdateDeleteScheduledMessages => true,
            // Secret chat lifecycle and read-receipt updates carry no pts/qts and must be recovered after reconnect
            TUpdateEncryption or TUpdateEncryptedMessagesRead => true,
            // Only the profile of the user itself, a change pushed to every contact would grow their sequences
            TUpdateUser p => p.UserId == ownerUserId,
            TUpdateUserEmojiStatus p => p.UserId == ownerUserId,
            TUpdateUserName p => p.UserId == ownerUserId,
            TUpdateUserPhone p => p.UserId == ownerUserId,
            _ => false
        };
    }

    /// <summary>
    /// The number of pts the updates of the entry consume, it differs from <see cref="UpdateLogEntry.PtsCount"/> when
    /// the pts were not allocated contiguously.
    /// </summary>
    public static int GetConsumedPtsCount(UpdateLogEntry entry)
    {
        return entry.Updates?.Sum(p =>
                   TryGetPts(entry.Box.OwnerId, p, out _, out _, out var ptsCount)
                       ? ptsCount
                       : (TryGetQts(entry.Box.OwnerId, p, out _, out _) ? 1 : 0)) ??
               entry.PtsCount;
    }

    /// <summary>
    /// Moves the pts/qts of the updates by <paramref name="delta"/>, used when an entry gets new pts/qts.
    /// The updates are changed in place, so a push of the same objects carries the new values.
    /// </summary>
    public static void ShiftPts(IEnumerable<IUpdate>? updates, int delta)
    {
        if (updates == null || delta == 0)
        {
            return;
        }

        foreach (var update in updates)
        {
            switch (update)
            {
                case TUpdateNewChannelMessage p: p.Pts += delta; break;
                case TUpdateEditChannelMessage p: p.Pts += delta; break;
                case TUpdateDeleteChannelMessages p: p.Pts += delta; break;
                case TUpdatePinnedChannelMessages p: p.Pts += delta; break;
                case TUpdateChannelWebPage p: p.Pts += delta; break;
                case TUpdateNewMessage p: p.Pts += delta; break;
                case TUpdateEditMessage p: p.Pts += delta; break;
                case TUpdateDeleteMessages p: p.Pts += delta; break;
                case TUpdateReadHistoryInbox p: p.Pts += delta; break;
                case TUpdateReadHistoryOutbox p: p.Pts += delta; break;
                case TUpdateReadMessagesContents p: p.Pts += delta; break;
                case TUpdatePinnedMessages p: p.Pts += delta; break;
                case TUpdateWebPage p: p.Pts += delta; break;
                case TUpdateFolderPeers p: p.Pts += delta; break;
                case TUpdateMessageWidgetData p: p.Pts += delta; break;
                case TUpdateNewEncryptedMessage p: p.Qts += delta; break;
                case TUpdateBotBusinessConnect p: p.Qts += delta; break;
                case TUpdateBotNewBusinessMessage p: p.Qts += delta; break;
                case TUpdateBotEditBusinessMessage p: p.Qts += delta; break;
                case TUpdateBotDeleteBusinessMessage p: p.Qts += delta; break;
                case TUpdateBotMessageReaction p: p.Qts += delta; break;
                case TUpdateBotMessageReactions p: p.Qts += delta; break;
                case TUpdateBotChatInviteRequester p: p.Qts += delta; break;
                case TUpdateBotStopped p: p.Qts += delta; break;
                case TUpdateBotChatBoost p: p.Qts += delta; break;
                case TUpdateBotPurchasedPaidMedia p: p.Qts += delta; break;
                case TUpdateBotStarsSubscription p: p.Qts += delta; break;
                case TUpdateBotGuestChatQuery p: p.Qts += delta; break;
                case TUpdateChannelParticipant p: p.Qts += delta; break;
                case TUpdateChatParticipant p: p.Qts += delta; break;
                case TUpdateManagedBot p: p.Qts += delta; break;
                case TUpdateMessagePollVote p: p.Qts += delta; break;
            }
        }
    }

    public static void ShiftShortUpdatePts(IUpdates updates, int delta)
    {
        if (delta == 0)
        {
            return;
        }

        switch (updates)
        {
            case TUpdateShortMessage p: p.Pts += delta; break;
            case TUpdateShortSentMessage p: p.Pts += delta; break;
            case TUpdateShortChatMessage p: p.Pts += delta; break;
        }
    }

    public static void ShiftUpdatesPts(IUpdates updates, int delta)
    {
        if (delta == 0)
        {
            return;
        }

        switch (updates)
        {
            case TUpdates tUpdates:
                ShiftPts(tUpdates.Updates, delta);
                break;
            case TUpdatesCombined updatesCombined:
                ShiftPts(updatesCombined.Updates, delta);
                break;
            case TUpdateShort updateShort:
                ShiftPts([updateShort.Update], delta);
                break;
            default:
                ShiftShortUpdatePts(updates, delta);
                break;
        }
    }

    public static int? GetMaxPts(long ownerPeerId, IUpdates updates)
    {
        switch (updates)
        {
            case TUpdateShortMessage p:
                return p.Pts > 0 ? p.Pts : null;
            case TUpdateShortSentMessage p:
                return p.Pts > 0 ? p.Pts : null;
            case TUpdateShortChatMessage p:
                return p.Pts > 0 ? p.Pts : null;
        }

        IEnumerable<IUpdate> innerUpdates = updates switch
        {
            TUpdates p => p.Updates,
            TUpdatesCombined p => p.Updates,
            TUpdateShort p => [p.Update],
            _ => []
        };

        int? maxPts = null;
        foreach (var update in innerUpdates)
        {
            if (TryGetPts(ownerPeerId, update, out var box, out var pts, out _) && box.OwnerId == ownerPeerId)
            {
                maxPts = maxPts.HasValue ? Math.Max(maxPts.Value, pts) : pts;
            }
        }

        return maxPts;
    }

    public static int GetSeq(IUpdates updates)
    {
        return updates switch
        {
            TUpdates p => p.Seq,
            TUpdatesCombined p => p.Seq,
            _ => 0
        };
    }

    public static int SyncPtsAndSeq(IUpdates target, IUpdates source, long ownerPeerId, int originalPts)
    {
        var finalPts = GetMaxPts(ownerPeerId, source) ?? originalPts;
        var delta = finalPts - originalPts;
        if (delta != 0)
        {
            ShiftUpdatesPts(target, delta);
        }

        var seq = GetSeq(source);
        if (seq > 0)
        {
            switch (target)
            {
                case TUpdates tUpdates:
                    tUpdates.Seq = seq;
                    break;
                case TUpdatesCombined updatesCombined:
                    updatesCombined.SeqStart = seq;
                    updatesCombined.Seq = seq;
                    break;
            }
        }

        return finalPts;
    }

    public static bool TryGetQts(long ownerPeerId, IUpdate update, out UpdateBoxKey box, out int qts)
    {
        qts = update switch
        {
            TUpdateNewEncryptedMessage p => p.Qts,
            TUpdateBotBusinessConnect p => p.Qts,
            TUpdateBotNewBusinessMessage p => p.Qts,
            TUpdateBotEditBusinessMessage p => p.Qts,
            TUpdateBotDeleteBusinessMessage p => p.Qts,
            TUpdateBotMessageReaction p => p.Qts,
            TUpdateBotMessageReactions p => p.Qts,
            TUpdateBotChatInviteRequester p => p.Qts,
            TUpdateBotStopped p => p.Qts,
            TUpdateBotChatBoost p => p.Qts,
            TUpdateBotPurchasedPaidMedia p => p.Qts,
            TUpdateBotStarsSubscription p => p.Qts,
            TUpdateBotGuestChatQuery p => p.Qts,
            TUpdateChannelParticipant p => p.Qts,
            TUpdateChatParticipant p => p.Qts,
            TUpdateManagedBot p => p.Qts,
            TUpdateMessagePollVote p => p.Qts,
            _ => 0
        };

        if (qts <= 0 || UpdateBoxKey.ForPts(ownerPeerId).Type != UpdateBoxType.UserCommon)
        {
            box = default;
            qts = 0;
            return false;
        }

        box = UpdateBoxKey.ForQts(ownerPeerId);
        return true;
    }

    public static string CreateSourceId(string? sourceEventId, UpdateBoxKey box, int pts)
    {
        return sourceEventId == null ? $"{box}:{pts}" : $"{sourceEventId}:{box}:{pts}";
    }

    /// <summary>
    /// The box and pts of a pts-consuming update.
    /// </summary>
    public static bool TryGetPts(long ownerPeerId, IUpdate update, out UpdateBoxKey box, out int pts, out int ptsCount)
    {
        long? channelId = null;
        switch (update)
        {
            case TUpdateNewChannelMessage p:
                (channelId, pts, ptsCount) = (GetChannelId(p.Message), p.Pts, p.PtsCount);
                break;
            case TUpdateEditChannelMessage p:
                (channelId, pts, ptsCount) = (GetChannelId(p.Message), p.Pts, p.PtsCount);
                break;
            case TUpdateDeleteChannelMessages p:
                (channelId, pts, ptsCount) = (p.ChannelId, p.Pts, p.PtsCount);
                break;
            case TUpdatePinnedChannelMessages p:
                (channelId, pts, ptsCount) = (p.ChannelId, p.Pts, p.PtsCount);
                break;
            case TUpdateChannelWebPage p:
                (channelId, pts, ptsCount) = (p.ChannelId, p.Pts, p.PtsCount);
                break;
            case TUpdateNewMessage p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateEditMessage p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateDeleteMessages p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateReadHistoryInbox p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateReadHistoryOutbox p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateReadMessagesContents p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdatePinnedMessages p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateWebPage p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateFolderPeers p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            case TUpdateMessageWidgetData p:
                (pts, ptsCount) = (p.Pts, p.PtsCount);
                break;
            default:
                box = default;
                pts = 0;
                ptsCount = 0;
                return false;
        }

        if (pts <= 0 || ptsCount <= 0 || ptsCount > pts)
        {
            box = default;
            return false;
        }

        if (channelId.HasValue)
        {
            box = new UpdateBoxKey(UpdateBoxType.Channel, channelId.Value);
            return channelId.Value != 0;
        }

        box = UpdateBoxKey.ForPts(ownerPeerId);
        return true;
    }

    private static long? GetChannelId(IMessage message)
    {
        var peer = message switch
        {
            TMessage m => m.PeerId,
            TMessageService m => m.PeerId,
            _ => null
        };

        return (peer as TPeerChannel)?.ChannelId ?? 0;
    }

    private static TUpdateNewMessage ToUpdateNewMessage(long ownerPeerId, TUpdateShortMessage updateShortMessage)
    {
        var otherUser = new TPeerUser { UserId = updateShortMessage.UserId };
        return new TUpdateNewMessage
        {
            Message = new TMessage
            {
                Out = updateShortMessage.Out,
                Mentioned = updateShortMessage.Mentioned,
                MediaUnread = updateShortMessage.MediaUnread,
                Silent = updateShortMessage.Silent,
                Id = updateShortMessage.Id,
                FromId = updateShortMessage.Out ? new TPeerUser { UserId = ownerPeerId } : otherUser,
                PeerId = otherUser,
                Message = updateShortMessage.Message,
                Date = updateShortMessage.Date,
                FwdFrom = updateShortMessage.FwdFrom,
                ViaBotId = updateShortMessage.ViaBotId,
                ReplyTo = updateShortMessage.ReplyTo,
                Entities = updateShortMessage.Entities,
                TtlPeriod = updateShortMessage.TtlPeriod
            },
            Pts = updateShortMessage.Pts,
            PtsCount = updateShortMessage.PtsCount
        };
    }

    private readonly record struct BoxUpdateItem(IUpdate Update, int Pts, int PtsCount)
    {
        public int PtsStart => Pts - PtsCount + 1;
    }

    private sealed class BoxUpdates
    {
        public List<IUpdate> Updates { get; } = [];
        public List<int> MessageIds { get; } = [];
        public bool HasSnapshot { get; init; } = true;
        public int Pts { get; private set; }
        public int PtsStart { get; private set; } = int.MaxValue;

        public void Add(IUpdate? update, int pts, int ptsCount)
        {
            Pts = Math.Max(Pts, pts);
            PtsStart = Math.Min(PtsStart, pts - ptsCount + 1);
            if (update == null)
            {
                return;
            }

            Updates.Add(update);
            var messageId = update switch
            {
                TUpdateNewMessage p => p.Message.Id,
                TUpdateEditMessage p => p.Message.Id,
                TUpdateNewChannelMessage p => p.Message.Id,
                TUpdateEditChannelMessage p => p.Message.Id,
                _ => (int?)null
            };
            if (messageId.HasValue)
            {
                MessageIds.Add(messageId.Value);
            }
        }
    }
}
