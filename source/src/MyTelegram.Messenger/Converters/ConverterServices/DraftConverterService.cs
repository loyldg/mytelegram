namespace MyTelegram.Messenger.Converters.ConverterServices;

public class DraftConverterService(
    IDraftMessageConverter draftMessageConverter
) : ITransientDependency, IDraftConverterService
{
    public TDraftMessage ToDraftMessage(IDraftReadModel draftReadModel)
    {
        var draftMessage = draftMessageConverter.ToDraftMessage(draftReadModel);

        return draftMessage;
    }
}