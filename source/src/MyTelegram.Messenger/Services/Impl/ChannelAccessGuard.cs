namespace MyTelegram.Messenger.Services.Impl;

public class ChannelAccessGuard(IQueryProcessor queryProcessor, IChannelAppService channelAppService)
    : IChannelAccessGuard, ITransientDependency
{
    private const ChannelAccessRequirement MembershipRequirements =
        ChannelAccessRequirement.View | ChannelAccessRequirement.Member | ChannelAccessRequirement.Write;

    public async Task<ChannelAccessContext> EnsureAsync(
        long userId,
        long channelId,
        ChannelAccessRequirement requirement,
        Func<ChatAdminRights, bool>? adminRight = null,
        ChannelAccessErrors? errors = null)
    {
        errors ??= ChannelAccessErrors.Default;
        var channelReadModel = await channelAppService.GetAsync(channelId, false);
        channelReadModel.ThrowExceptionIfChannelDeleted();

        var isCreator = channelReadModel.CreatorId == userId;
        var admin = channelReadModel.AdminList.FirstOrDefault(p => p.UserId == userId);
        IChannelMemberReadModel? channelMemberReadModel = null;
        if ((requirement & MembershipRequirements) != 0)
        {
            channelMemberReadModel =
                await queryProcessor.ProcessAsync(new GetChannelMemberByUserIdQuery(channelId, userId));
        }

        var context = new ChannelAccessContext(channelReadModel, channelMemberReadModel, admin, isCreator);

        if ((requirement & MembershipRequirements) != 0 && !context.IsAdmin && channelMemberReadModel is { Kicked: true })
        {
            RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
        }

        if (requirement.HasFlag(ChannelAccessRequirement.View) && !context.IsActiveMember)
        {
            await channelAppService.CheckPrivateChannelAccessAsync(userId, channelId);
        }

        if (requirement.HasFlag(ChannelAccessRequirement.Member) && !context.IsActiveMember)
        {
            errors.NotMember.ThrowRpcError();
        }

        if (requirement.HasFlag(ChannelAccessRequirement.Write))
        {
            CheckWriteAccess(context, errors);
        }

        if (requirement.HasFlag(ChannelAccessRequirement.Admin))
        {
            var hasAdminRight = adminRight == null ? context.IsAdmin : context.HasAdminRight(adminRight);
            if (!hasAdminRight)
            {
                errors.AdminRequired.ThrowRpcError();
            }
        }

        return context;
    }

    public async Task<ChannelAccessContext> EnsureCanPinMessagesAsync(long userId, long channelId)
    {
        var context = await EnsureAsync(userId, channelId, ChannelAccessRequirement.Member,
            errors: ChannelAccessErrors.Default with { NotMember = RpcErrors.RpcErrors400.ChatAdminRequired });
        var channelReadModel = context.Channel;
        if (channelReadModel.Broadcast)
        {
            if (!context.HasAdminRight(p => p.EditMessages))
            {
                RpcErrors.RpcErrors400.ChatAdminRequired.ThrowRpcError();
            }

            return context;
        }

        if (context.HasAdminRight(p => p.PinMessages))
        {
            return context;
        }

        var defaultBannedRights = channelReadModel.DefaultBannedRights ?? ChatBannedRights.CreateDefaultBannedRights();
        if (defaultBannedRights.PinMessages)
        {
            RpcErrors.RpcErrors400.ChatAdminRequired.ThrowRpcError();
        }

        // Admins are not affected by member restrictions
        if (context.IsAdmin)
        {
            return context;
        }

        var member = context.Member;
        // until_date: 0 means forever, otherwise the restriction expires at until_date
        if (member is { BannedRights: not 0 } &&
            (member.UntilDate == 0 || member.UntilDate > DateTime.UtcNow.ToTimestamp()) &&
            ChatBannedRights.FromValue(member.BannedRights, member.UntilDate).PinMessages)
        {
            RpcErrors.RpcErrors400.ChatAdminRequired.ThrowRpcError();
        }

        return context;
    }

    private static void CheckWriteAccess(ChannelAccessContext context, ChannelAccessErrors errors)
    {
        var channelReadModel = context.Channel;
        if (channelReadModel.Broadcast)
        {
            if (!context.HasAdminRight(p => p.PostMessages))
            {
                errors.WriteForbidden.ThrowRpcError();
            }

            return;
        }

        // Creator and admins are not affected by default banned rights or member restrictions
        if (context.IsAdmin)
        {
            return;
        }

        var defaultBannedRights = channelReadModel.DefaultBannedRights ?? ChatBannedRights.CreateDefaultBannedRights();
        if (defaultBannedRights.SendMessages)
        {
            errors.WriteForbidden.ThrowRpcError();
        }

        var member = context.Member;
        // until_date: 0 means forever, otherwise the restriction expires at until_date
        if (member is { Left: false, BannedRights: not 0 } &&
            (member.UntilDate == 0 || member.UntilDate > DateTime.UtcNow.ToTimestamp()) &&
            ChatBannedRights.FromValue(member.BannedRights, member.UntilDate).SendMessages)
        {
            errors.MemberRestricted.ThrowRpcError();
        }
    }
}
