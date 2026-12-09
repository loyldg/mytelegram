namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.getVoipModels" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetVoipModelsHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetVoipModels, TVector<MyTelegram.Schema.IVoipModel>>
{
    protected override Task<TVector<MyTelegram.Schema.IVoipModel>> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestGetVoipModels obj)
    {
        throw new NotImplementedException();
    }
}
