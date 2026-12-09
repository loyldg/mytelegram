
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class TranscribeAudioFileHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestTranscribeAudioFile, MyTelegram.Schema.Messages.ITranscribedAudio>
{
    protected override Task<MyTelegram.Schema.Messages.ITranscribedAudio> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestTranscribeAudioFile obj)
    {
        throw new NotImplementedException();
    }
}

