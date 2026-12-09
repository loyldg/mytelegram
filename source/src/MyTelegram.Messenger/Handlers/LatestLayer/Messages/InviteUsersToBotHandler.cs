namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.inviteUsersToBot" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class InviteUsersToBotHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestInviteUsersToBot, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestInviteUsersToBot obj)
    {
        throw new NotImplementedException();
    }
}
