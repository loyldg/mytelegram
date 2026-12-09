namespace MyTelegram.Messenger.Services.Impl;

public class ChannelAppService(IQueryProcessor queryProcessor,
    IReadModelCacheHelper<IChannelReadModel> channelReadModelCacheHelper,
    IRpcErrorHelper rpcErrorHelper,
    IReadModelCacheHelper<IChannelFullReadModel> channelFullReadModelCacheHelper) :
    ReadModelWithCacheAppService<IChannelReadModel>(channelReadModelCacheHelper),
    IChannelAppService, ITransientDependency
{
    public override async Task<IChannelReadModel> GetAsync(long id, bool throwIfNotExists = true)
    {
        var channelReadModel = await base.GetAsync(id, false);
        if (channelReadModel == null!)
        {
            if (throwIfNotExists)
            {
                RpcErrors.RpcErrors400.ChannelInvalid.ThrowRpcError();
            }
        }

        return channelReadModel!;
    }

    public async Task CheckPrivateChannelAccessAsync(long userId, long channelId)
    {
        var rpcError = await CheckPrivateChannelAccessCoreAsync(userId, channelId, false);
        rpcError?.ThrowRpcError();
    }

    public Task<IChannelFullReadModel?> GetChannelFullAsync(long channelId)
    {
        return channelFullReadModelCacheHelper.GetOrCreateAsync(channelId,
            () => queryProcessor.ProcessAsync(new GetChannelFullByIdQuery(channelId)), p => p.Id);
    }

    protected override Task<IChannelReadModel?> GetReadModelAsync(long id)
    {
        return queryProcessor.ProcessAsync(new GetChannelByIdQuery(id));
    }

    protected override string GetReadModelId(IChannelReadModel readModel) => readModel.Id;

    protected override long GetReadModelKey(IChannelReadModel readModel) => readModel.ChannelId;
    protected override Task<IChannelReadModel?> CreateNonExistsReadModelAsync(long id)
    {
        return Task.FromResult<IChannelReadModel?>(null);
    }

    protected override Task<IReadOnlyCollection<IChannelReadModel>> GetReadModelListAsync(List<long> ids)
    {
        return queryProcessor.ProcessAsync(new GetChannelByChannelIdListQuery(ids));
    }

    public async Task<bool> IsChannelMemberAsync(long userId, long channelId)
    {
        var channelMemberReadModel = await queryProcessor
            .ProcessAsync(new GetChannelMemberByUserIdQuery(channelId, userId));

        return channelMemberReadModel is { Kicked: false, Left: false };
    }

    public async Task<bool> SendRpcErrorIfNotChannelMemberAsync(IRequestInput input, long channelId)
    {
        var channelReadModel = await GetAsync(channelId);
        return await SendRpcErrorIfNotChannelMemberAsync(input, channelReadModel);
    }

    public async Task<bool> SendRpcErrorIfNotChannelMemberAsync(IRequestInput input, IChannelReadModel channelReadModel)
    {
        var rpcError = await CheckPrivateChannelAccessCoreAsync(input.UserId, channelReadModel.ChannelId, true);
        if (rpcError != null)
        {
            await rpcErrorHelper.ThrowRpcErrorAsync(input, rpcError.Value);
            return true;
        }

        return false;
    }

    protected override bool IsValidReadModel(IChannelReadModel readModel)
    {
        return !readModel.IsDeleted;
    }

    private async Task<RpcError?> CheckPrivateChannelAccessCoreAsync(long userId, long channelId, bool allowMonoForum)
    {
        var channelReadModel = await GetAsync(channelId, false);
        if (channelReadModel == null!)
        {
            return RpcErrors.RpcErrors400.ChannelInvalid;
        }

        if (!string.IsNullOrEmpty(channelReadModel!.UserName))
        {
            return null;
        }

        if (channelReadModel.Broadcast)
        {
            if (!await IsChannelMemberAsync(userId, channelId))
            {
                return RpcErrors.RpcErrors400.ChannelPrivate;
            }
        }
        else
        {
            // Megagroup
            if (channelReadModel.LinkedChatId > 0)
            {
                var linkedBroadcastChannelReadModel = await GetAsync(channelReadModel.LinkedChatId.Value);
                // If linked channel is private, throw errors for Non-members
                if (string.IsNullOrEmpty(linkedBroadcastChannelReadModel.UserName))
                {
                    if (!await IsChannelMemberAsync(userId, channelId))
                    {
                        return RpcErrors.RpcErrors400.ChannelPrivate;
                    }
                }
            }
            else
            {
                if (!await IsChannelMemberAsync(userId, channelId))
                {
                    return RpcErrors.RpcErrors400.ChannelPrivate;
                }
            }
        }

        return null;
    }
}