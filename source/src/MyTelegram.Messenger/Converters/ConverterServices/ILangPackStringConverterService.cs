namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface ILangPackStringConverterService
{
    ILangPackString ToLangPackString(LanguageTextItem item);
    List<ILangPackString> ToLangPackStrings(IReadOnlyCollection<LanguageTextItem> items);
}