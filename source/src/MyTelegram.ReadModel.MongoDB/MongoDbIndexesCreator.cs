namespace MyTelegram.ReadModel.MongoDB;

public class MongoDbIndexesCreator(
    IMongoDatabase database,
    IReadModelDescriptionProvider descriptionProvider,
    IMongoDbEventPersistenceInitializer eventPersistenceInitializer)
    : MongoDbIndexesCreatorBase(database,
        descriptionProvider,
        eventPersistenceInitializer), ITransientDependency
{
    protected override async Task CreateAllIndexesCoreAsync()
    {
        await CreateIndexAsync<DialogReadModel>(p => p.OwnerId);
        await CreateCompoundIndexAsync(
            Builders<DialogReadModel>.IndexKeys
                .Ascending(p => p.OwnerId)
                .Descending(p => p.TopMessage));

        await CreateIndexAsync<MessageReadModel>(p => p.MessageId);
        await CreateIndexAsync<MessageReadModel>(p => p.OwnerPeerId);
        await CreateIndexAsync<MessageReadModel>(p => p.MessageType);
        await CreateIndexAsync<MessageReadModel>(p => p.Pts);
        await CreateIndexAsync<MessageReadModel>(p => p.ToPeerType);
        await CreateIndexAsync<MessageReadModel>(p => p.SendMessageType);
        await CreateCompoundIndexAsync(
            Builders<MessageReadModel>.IndexKeys
                .Ascending(p => p.OwnerPeerId)
                .Ascending(p => p.ToPeerId)
                .Descending(p => p.MessageId));
        await CreateCompoundIndexAsync(
            Builders<MessageReadModel>.IndexKeys
                .Ascending(p => p.OwnerPeerId)
                .Ascending(p => p.Pts));
        await CreateCompoundIndexAsync(
            Builders<MessageReadModel>.IndexKeys
                .Ascending(p => p.OwnerPeerId)
                .Descending(p => p.MessageId));

        await CreateIndexAsync<UserReadModel>(p => p.UserId);
        await CreateIndexAsync<UserReadModel>(p => p.PhoneNumber);
        await CreateIndexAsync<UserReadModel>(p => p.FirstName);
        await CreateIndexAsync<ChannelReadModel>(p => p.ChannelId);
        await CreateIndexAsync<ChannelFullReadModel>(p => p.ChannelId);
        await CreateIndexAsync<ChannelMemberReadModel>(p => p.ChannelId);
        await CreateIndexAsync<ChannelMemberReadModel>(p => p.UserId);
        await CreateCompoundIndexAsync<ChannelMemberReadModel>(p => p.ChannelId, p => p.UserId);

        await CreateIndexAsync<DeviceReadModel>(p => p.PermAuthKeyId);
        await CreateIndexAsync<DeviceReadModel>(p => p.UserId);

        await CreateIndexAsync<ContactReadModel>(p => p.SelfUserId);
        await CreateIndexAsync<ContactReadModel>(p => p.TargetUserId);
        await CreateCompoundIndexAsync<ContactReadModel>(p => p.SelfUserId, p => p.TargetUserId);

        await CreateIndexAsync<UserNameReadModel>(p => p.UserName);
        await CreateIndexAsync<UserNameReadModel>(p => p.PeerId);

        await CreateIndexAsync<ReadingHistoryReadModel>(p => p.MessageId);
        await CreateIndexAsync<ReadingHistoryReadModel>(p => p.TargetPeerId);
        await CreateCompoundIndexAsync<ReadingHistoryReadModel>(p => p.TargetPeerId, p => p.MessageId);

        await CreateIndexAsync<PtsReadModel>(p => p.PeerId);

        await CreateIndexAsync<RpcResultReadModel>(p => p.ReqMsgId);

        await CreateIndexAsync<ReplyReadModel>(p => p.ChannelId);
        await CreateIndexAsync<ReplyReadModel>(p => p.MessageId);
        await CreateCompoundIndexAsync<ReplyReadModel>(p => p.ChannelId, p => p.MessageId);

        await CreateIndexAsync<DialogFilterReadModel>(p => p.OwnerUserId);
        await CreateIndexAsync<PollReadModel>(p => p.ToPeerId);
        await CreateIndexAsync<PollReadModel>(p => p.PollId);
        await CreateIndexAsync<PollAnswerVoterReadModel>(p => p.PollId);
        await CreateCompoundIndexAsync<PollAnswerVoterReadModel>(p => p.PollId, p => p.VoterPeerId);
        await CreateIndexAsync<PollAnswerVoterReadModel>(p => p.Option);

        await CreateIndexAsync<LanguageReadModel>(p => p.LanguageCode);
        await CreateIndexAsync<LanguageTextReadModel>(p => p.LanguageCode);
        await CreateCompoundIndexAsync<LanguageTextReadModel>(p => p.LanguageCode, p => p.Platform);

        await CreateCompoundIndexAsync<UserConfigReadModel>(p => p.UserId, p => p.Key);

        await CreateCompoundIndexAsync(
            Builders<MessageTokenReadModel>.IndexKeys
                .Ascending(p => p.OwnerPeerId)
                .Ascending(p => p.ToPeerId)
                .Descending(p => p.MessageId));
        await CreateIndexAsync<MessageTokenReadModel>(p => p.Tokens);
    }
}
