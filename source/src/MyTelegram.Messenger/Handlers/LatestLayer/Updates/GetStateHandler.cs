using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Updates;
/// <summary>
/// Returns a current state of updates.
/// <para><c>See <a href="https://corefork.telegram.org/method/updates.getState"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class GetStateHandler(IUpdateDifferenceService updateDifferenceService)
    : RpcResultObjectHandler<MyTelegram.Schema.Updates.RequestGetState, MyTelegram.Schema.Updates.IState>
{
    protected override async Task<IState> HandleCoreAsync(IRequestInput input, RequestGetState obj)
    {
        if (input.UserId == 0)
        {
            RpcErrors.RpcErrors403.UserInvalid.ThrowRpcError();
        }

        // The pts/qts/seq are the commit horizons of the update log: every update up to them can be returned by getDifference
        var pts = await updateDifferenceService.GetUserPtsAsync(input.UserId);
        var seq = await updateDifferenceService.GetUserSeqAsync(input.UserId);

        return new TState
        {
            Date = CurrentDate,
            Pts = pts,
            Seq = seq,
            UnreadCount = 0
        };
    }
}
