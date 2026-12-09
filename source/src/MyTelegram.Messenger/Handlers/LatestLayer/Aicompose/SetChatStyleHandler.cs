namespace MyTelegram.Messenger.Handlers.LatestLayer.AiCompose;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/aicompose.setChatStyle" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetChatStyleHandler : RpcResultObjectHandler<MyTelegram.Schema.AiCompose.RequestSetChatStyle, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.AiCompose.RequestSetChatStyle obj)
    {
        throw new NotImplementedException();
    }
}
