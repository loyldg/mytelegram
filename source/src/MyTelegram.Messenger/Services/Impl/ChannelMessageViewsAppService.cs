using System.Buffers.Binary;
using System.Globalization;
using IMessageViews = MyTelegram.Schema.IMessageViews;

namespace MyTelegram.Messenger.Services.Impl;

public class ChannelMessageViewsAppService(
    IQueryProcessor queryProcessor,
    ICommandBus commandBus,
    ILogger<ChannelMessageViewsAppService> logger)
    : IChannelMessageViewsAppService, ISingletonDependency
{
    public const int MaxIncrementMessageCount = 100;
    private const int FilterCount = 3;
    private const int FilterKeyLength = 20;

    // 1M views per day, and the data from the first day will be cleared after 3 days.
    // 1M entries take up more than 2.5 MB of memory
    // We can increase this value based on the number of users in the system.
    private static readonly SimpleCuckooFilter[] Filters = [new(), new(), new()];

    // SimpleCuckooFilter is not thread-safe, every access to the filters must hold this lock
    private static readonly Lock FilterLock = new();

    private static readonly string ViewsFilterFileName = "views";
    private static readonly string ViewsFilterStateFileName = "views_state";
    private static int _currentIndex;
    private static DateTime _currentFilterDate = DateTime.UtcNow.Date;
    private static bool _filterFullLogged;

    public static void GenerateFilterKey(long selfUserId, long channelId, int messageId, Span<byte> key)
    {
        BinaryPrimitives.WriteInt64LittleEndian(key, selfUserId);
        BinaryPrimitives.WriteInt64LittleEndian(key.Slice(8), channelId);
        BinaryPrimitives.WriteInt32LittleEndian(key.Slice(16), messageId);
    }

    public async Task<IList<IMessageViews>> GetMessageViewsAsync(long selfUserId,
        IChannelReadModel channelReadModel,
        IList<int> messageIdList,
        bool increment)
    {
        var channelId = channelReadModel.ChannelId;
        var validMessageIdList = messageIdList.Where(p => p > 0).Distinct().ToList();
        var messageViews = validMessageIdList.Count == 0
            ? new Dictionary<int, MessageView>()
            : (await queryProcessor.ProcessAsync(new GetMessageViewsQuery(channelId, validMessageIdList)))
            .ToDictionary(k => k.MessageId, v => v);

        // Only broadcast channel posts have a view counter
        var markedMessages = increment && channelReadModel.Broadcast
            ? MarkAsViewed(selfUserId, channelId, validMessageIdList, messageViews)
            : [];
        var incrementedMessageIds = await IncrementViewsAsync(selfUserId, channelId, markedMessages);

        // Broadcast channel posts only have comments when a discussion group is linked
        var hasReplies = !channelReadModel.Broadcast || channelReadModel.LinkedChatId.HasValue;
        var replies = hasReplies && messageViews.Count > 0
            ? (await queryProcessor.ProcessAsync(new GetRepliesQuery(channelId, messageViews.Keys.ToList())))
            .ToDictionary(k => k.MessageId, v => v)
            : new Dictionary<int, IReplyReadModel>();

        var messageViewsToClient = new List<IMessageViews>(messageIdList.Count);
        foreach (var messageId in messageIdList)
        {
            if (messageId <= 0)
            {
                messageViewsToClient.Add(new Schema.TMessageViews { Views = 1 });
                continue;
            }

            if (!messageViews.TryGetValue(messageId, out var views))
            {
                messageViewsToClient.Add(new Schema.TMessageViews());
                continue;
            }

            messageViewsToClient.Add(new Schema.TMessageViews
            {
                // The read model is updated asynchronously, so add the view counted by this request
                Views = incrementedMessageIds.Contains(messageId) ? views.Views + 1 : views.Views,
                Replies = hasReplies ? CreateReplies(channelReadModel, replies.GetValueOrDefault(messageId)) : null
            });
        }

        return messageViewsToClient;
    }

    public void IncrementViews(long selfUserId, long channelId, int messageId)
    {
        Span<byte> key = stackalloc byte[FilterKeyLength];
        GenerateFilterKey(selfUserId, channelId, messageId, key);
        TryMarkAsViewed(key, out _);
    }

    public Task IncrementViewsIfNotIncrementedAsync(long selfUserId,
                    long authKeyId,
        long channelId,
        int messageId)
    {
        IncrementViews(selfUserId, channelId, messageId);

        return Task.CompletedTask;
    }

    public void LoadViewsFilters()
    {
        lock (FilterLock)
        {
            for (var i = 0; i < FilterCount; i++)
            {
                LoadViewsFilterDataFromLocalCachedFile(i + 1, Filters[i]);
            }

            LoadViewsFilterState();
        }

        RotateIfNeeded(DateTime.UtcNow);
    }

    public void RotateIfNeeded(DateTime utcNow)
    {
        var today = utcNow.Date;
        lock (FilterLock)
        {
            // Clearing more filters than we have would only clear the same filters again
            var days = Math.Min((int)(today - _currentFilterDate).TotalDays, FilterCount);
            for (var i = 0; i < days; i++)
            {
                _currentIndex = (_currentIndex + 1) % FilterCount;
                Filters[_currentIndex].Clear();
            }

            if (today > _currentFilterDate)
            {
                _currentFilterDate = today;
                _filterFullLogged = false;
            }

            if (days > 0)
            {
                logger.ChannelViewsFilterRotated(_currentIndex + 1);
            }
        }
    }

    public void RotateDaily()
    {
        RotateIfNeeded(DateTime.UtcNow);
    }

    public void SaveViewsFilters()
    {
        byte[][] filterData;
        int currentIndex;
        DateTime currentFilterDate;
        lock (FilterLock)
        {
            // Take a snapshot so that the files are written without holding the lock
            filterData = Filters.Select(p => p.GetData().ToArray()).ToArray();
            currentIndex = _currentIndex;
            currentFilterDate = _currentFilterDate;
        }

        try
        {
            for (var i = 0; i < FilterCount; i++)
            {
                WriteFileAtomically(GetFilterFilePath($"{ViewsFilterFileName}_{i + 1}"), filterData[i]);
            }

            var state = $"{currentIndex},{currentFilterDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}";
            WriteFileAtomically(GetFilterFilePath(ViewsFilterStateFileName), System.Text.Encoding.UTF8.GetBytes(state));
        }
        catch (Exception ex)
        {
            logger.ChannelViewsFilterSaveFailed(ex);
        }
    }

    private List<(int MessageId, int FilterIndex)> MarkAsViewed(long selfUserId,
        long channelId,
        List<int> messageIdList,
        Dictionary<int, MessageView> messageViews)
    {
        var markedMessages = new List<(int MessageId, int FilterIndex)>();
        Span<byte> key = stackalloc byte[FilterKeyLength];
        foreach (var messageId in messageIdList)
        {
            if (markedMessages.Count >= MaxIncrementMessageCount)
            {
                break;
            }

            // Skip unknown messages and messages without a view counter, they would only pollute the filter
            if (!messageViews.TryGetValue(messageId, out var views) || views.Views == null)
            {
                continue;
            }

            GenerateFilterKey(selfUserId, channelId, messageId, key);
            if (TryMarkAsViewed(key, out var filterIndex))
            {
                markedMessages.Add((messageId, filterIndex));
            }
        }

        return markedMessages;
    }

    private async Task<HashSet<int>> IncrementViewsAsync(long selfUserId,
        long channelId,
        List<(int MessageId, int FilterIndex)> markedMessages)
    {
        var incrementedMessageIds = new HashSet<int>();
        if (markedMessages.Count == 0)
        {
            return incrementedMessageIds;
        }

        var results = await Task.WhenAll(markedMessages.Select(async p =>
        {
            try
            {
                await commandBus.PublishAsync(new IncrementViewsCommand(MessageId.Create(channelId, p.MessageId)));
                return true;
            }
            catch (Exception ex)
            {
                logger.ChannelMessageViewsIncrementFailed(ex, channelId, p.MessageId);
                return false;
            }
        }));

        for (var i = 0; i < results.Length; i++)
        {
            var (messageId, filterIndex) = markedMessages[i];
            if (results[i])
            {
                incrementedMessageIds.Add(messageId);
            }
            else
            {
                // The view was not counted, allow the next request to count it again
                UnmarkAsViewed(selfUserId, channelId, messageId, filterIndex);
            }
        }

        return incrementedMessageIds;
    }

    private static Schema.TMessageReplies CreateReplies(IChannelReadModel channelReadModel, IReplyReadModel? reply)
    {
        return new Schema.TMessageReplies
        {
            Comments = channelReadModel.Broadcast,
            ChannelId = channelReadModel.Broadcast ? reply?.CommentChannelId ?? channelReadModel.LinkedChatId : null,
            Replies = reply?.Replies ?? 0,
            RepliesPts = reply?.RepliesPts ?? 0,
            MaxId = reply?.MaxId,
            RecentRepliers = reply?.RecentRepliers?.Count > 0
                ? [.. reply.RecentRepliers.Select(peer => peer.ToPeer())]
                : []
        };
    }

    private bool TryMarkAsViewed(ReadOnlySpan<byte> key, out int filterIndex)
    {
        lock (FilterLock)
        {
            filterIndex = _currentIndex;
            foreach (var filter in Filters)
            {
                if (filter.Contains(key))
                {
                    return false;
                }
            }

            if (Filters[_currentIndex].Add(key))
            {
                return true;
            }

            // A full filter can no longer remember new views; counting them anyway would let views be inflated
            if (!_filterFullLogged)
            {
                _filterFullLogged = true;
                logger.ChannelMessageViewsFilterIsFull(_currentIndex + 1);
            }

            return false;
        }
    }

    private static void UnmarkAsViewed(long selfUserId, long channelId, int messageId, int filterIndex)
    {
        Span<byte> key = stackalloc byte[FilterKeyLength];
        GenerateFilterKey(selfUserId, channelId, messageId, key);
        lock (FilterLock)
        {
            Filters[filterIndex].Delete(key);
        }
    }

    private static string GetFilterFilePath(string fileName) => Path.Combine(AppContext.BaseDirectory, fileName);

    private static void WriteFileAtomically(string path, byte[] data)
    {
        var tempPath = $"{path}.tmp";
        File.WriteAllBytes(tempPath, data);
        File.Move(tempPath, path, true);
    }

    private void LoadViewsFilterState()
    {
        try
        {
            var path = GetFilterFilePath(ViewsFilterStateFileName);
            if (!File.Exists(path))
            {
                return;
            }

            var parts = File.ReadAllText(path).Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) &&
                index is >= 0 and < FilterCount &&
                DateTime.TryParseExact(parts[1],
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var date))
            {
                _currentIndex = index;
                _currentFilterDate = date.Date;
            }
            else
            {
                logger.ChannelMessageViewsFilterStateIsInvalid();
            }
        }
        catch (Exception ex)
        {
            logger.ChannelViewsFilterStateLoadFailed(ex);
        }
    }

    private void LoadViewsFilterDataFromLocalCachedFile(int index, SimpleCuckooFilter filter)
    {
        try
        {
            var viewsFileName = GetFilterFilePath($"{ViewsFilterFileName}_{index}");
            if (File.Exists(viewsFileName))
            {
                var filterData = File.ReadAllBytes(viewsFileName);
                var isLoaded = filter.LoadData(filterData);
                if (isLoaded)
                {
                    logger.ChannelMessageViewsFilterLoaded(index, filterData.Length);
                }
                else
                {
                    logger.ChannelMessageViewsFilterDataLoadFailed(index);
                }
            }
        }
        catch (Exception ex)
        {
            logger.ChannelViewsFilterDataLoadFailed(ex);
        }
    }
}
