namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;
/// <summary>
/// Validates a username and checks availability.
/// Possible errors
/// Code Type Description
/// 400 USERNAME_INVALID The provided username is not valid.
/// 400 USERNAME_OCCUPIED The provided username is already occupied.
/// 400 USERNAME_PURCHASE_AVAILABLE The specified username can be purchased on <a href="https://fragment.com/">https://fragment.com</a>.
/// <para><c>See <a href="https://corefork.telegram.org/method/account.checkUsername"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class CheckUsernameHandler(IUsernameHelper usernameHelper) : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestCheckUsername, IBool>
{
    protected override async Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestCheckUsername obj)
    {
        if (!usernameHelper.IsValidUsernameFormat(obj.Username))
        {
            RpcErrors.RpcErrors400.UsernameInvalid.ThrowRpcError();
        }

        var userId = input.ConnectedBotData?.UserId ?? input.UserId;
        var availability = await usernameHelper.GetAvailabilityAsync(obj.Username, userId.ToUserPeer());
        if (availability == UsernameAvailability.PurchaseAvailable)
        {
            RpcErrors.RpcErrors400.UsernamePurchaseAvailable.ThrowRpcError();
        }

        // Official clients show "username is taken" for boolFalse
        return availability is UsernameAvailability.Available or UsernameAvailability.OwnedBySelf
            ? new TBoolTrue()
            : new TBoolFalse();
    }
}
