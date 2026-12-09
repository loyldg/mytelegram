namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface IDialogFilterConverterService
{
    IDialogFilter? ToDialogFilter(DialogFilter? dialogFilter);
}