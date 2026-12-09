
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class GetTranscriptionLangsHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetTranscriptionLangs, MyTelegram.Schema.TVector<string>>
{
    protected override Task<MyTelegram.Schema.TVector<string>> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestGetTranscriptionLangs obj)
    {
        throw new NotImplementedException();
    }
}

