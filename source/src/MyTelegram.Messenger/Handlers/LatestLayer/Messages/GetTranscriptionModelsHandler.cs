namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.getTranscriptionModels" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetTranscriptionModelsHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetTranscriptionModels, TVector<MyTelegram.Schema.ITranscriptionModel>>
{
    protected override async Task<TVector<MyTelegram.Schema.ITranscriptionModel>> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestGetTranscriptionModels obj)
    {
        return new TVector<ITranscriptionModel>();
    }
}
