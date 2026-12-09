namespace MyTelegram.Messenger.Converters.TLObjects.Interfaces;

public interface ILangPackStringConverter : ILayeredConverter
{
    ILangPackString ToLanguage(LanguageTextItem languageTextItem);
    List<ILangPackString> ToLanguageList(IEnumerable<LanguageTextItem> languageTextItems);
}