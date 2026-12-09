namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface IDraftConverterService
{
    TDraftMessage ToDraftMessage(IDraftReadModel draftReadModel);
}