namespace MyTelegram.Messenger.Converters.ConverterServices.Messages;

public interface IReadHistoryConverterService
{
    IUpdates ToReadHistoryUpdates(UpdateOutboxMaxIdCompletedSagaEvent eventData);
}