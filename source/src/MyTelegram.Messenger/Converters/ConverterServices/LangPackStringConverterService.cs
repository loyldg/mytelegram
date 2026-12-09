namespace MyTelegram.Messenger.Converters.ConverterServices;

public class LangPackStringConverterService(ILangPackStringConverter langPackStringConverter) : ILangPackStringConverterService, ITransientDependency
{
    public ILangPackString ToLangPackString(LanguageTextItem item)
    {
        return langPackStringConverter.ToLanguage(item);
    }

    public List<ILangPackString> ToLangPackStrings(IReadOnlyCollection<LanguageTextItem> items)
    {
        return langPackStringConverter.ToLanguageList(items);
    }
}
