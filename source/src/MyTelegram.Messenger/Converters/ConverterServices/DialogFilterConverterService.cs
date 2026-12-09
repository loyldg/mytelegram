namespace MyTelegram.Messenger.Converters.ConverterServices;

public class DialogFilterConverterService(
    IDialogFilterConverter dialogFilterConverter
    ) : IDialogFilterConverterService, ITransientDependency
{
    public IDialogFilter? ToDialogFilter(DialogFilter? dialogFilter)
    {
        IDialogFilter? filter = null;
        if (dialogFilter != null)
        {
            filter = dialogFilterConverter.ToDialogFilter(dialogFilter);
        }

        return filter;
    }
}