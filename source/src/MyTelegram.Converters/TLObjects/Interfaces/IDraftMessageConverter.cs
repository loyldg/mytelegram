namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IDraftMessageConverter : ILayeredConverter
{
    TDraftMessage ToDraftMessage(IDraftReadModel draftReadModel);
    TDraftMessage ToDraftMessage(Draft draft);
}