namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface IMessageConverterService
{
    IMessage ToMessage(long selfUserId, IMessageReadModel readModel,
        IPollReadModel? pollReadModel = null,
        List<string>? chosenOptions = null);

    List<IMessage> ToMessageList(long selfUserId,
        IReadOnlyCollection<IMessageReadModel> messageReadModels,
        IReadOnlyCollection<IPollReadModel>? pollReadModels,
        IReadOnlyCollection<IPollAnswerVoterReadModel>? pollAnswerVoterReadModels
    );

    IMessage ToMessage(
        long selfUserId,
        MessageItem item,
        bool mentioned = false
    );

    string DecryptMessage(long ownerPeerId, int messageId, ReadOnlyMemory<byte>? encryptedData);
}