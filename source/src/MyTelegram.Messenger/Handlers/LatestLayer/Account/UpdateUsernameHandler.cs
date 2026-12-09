namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;
/// <summary>
/// Changes username for the current user.
/// Possible errors
/// Code Type Description
/// 400 USERNAME_INVALID The provided username is not valid.
/// 400 USERNAME_NOT_MODIFIED The username was not modified.
/// 400 USERNAME_OCCUPIED The provided username is already occupied.
/// 400 USERNAME_PURCHASE_AVAILABLE The specified username can be purchased on <a href="https://fragment.com/">https://fragment.com</a>.
/// <para><c>See <a href="https://corefork.telegram.org/method/account.updateUsername"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class UpdateUsernameHandler(ICommandBus commandBus, IUserAppService userAppService, IUsernameHelper usernameHelper,
    IOptionsMonitor<MyTelegramMessengerServerOptions> optionsMonitor) : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestUpdateUsername, MyTelegram.Schema.IUser>
{
    protected override async Task<IUser> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestUpdateUsername obj)
    {
        var userId = input.ConnectedBotData?.UserId ?? input.UserId;
        var userPeer = userId.ToUserPeer();
        var newUserName = obj.Username ?? string.Empty;

        var userReadModel = await userAppService.GetAsync(userId);

        var oldUserName = userReadModel.UserName ?? string.Empty;
        if (string.Equals(newUserName, oldUserName, StringComparison.OrdinalIgnoreCase))
        {
            RpcErrors.RpcErrors400.UsernameNotModified.ThrowRpcError();
        }

        if (newUserName.Length > 0)
        {
            await usernameHelper.EnsureUsernameCanBeAssignedAsync(newUserName, userPeer);
        }

        // Removing the username targets the aggregate of the old username, it checks that the name belongs to this user
        var userNameId = UserNameId.Create(newUserName.Length > 0 ? newUserName : oldUserName);
        var command = new UpdateUserNameCommand(userNameId, input.ToRequestInfo(), userPeer, newUserName, oldUserName);
        await commandBus.PublishAsync(command);
        return null!;
    }
}
