namespace MyTelegram.Messenger.Converters.TLObjects.LatestLayer;

public class LangPackStringConverter : ILangPackStringConverter, ITransientDependency
{
    public int Layer => Layers.LayerLatest;
    public ILangPackString ToLanguage(LanguageTextItem languageTextItem)
    {
        if (!string.IsNullOrEmpty(languageTextItem.Value))
        {
            return new TLangPackString
            {
                Key = languageTextItem.Key,
                Value = languageTextItem.Value
            };
        }

        if (string.IsNullOrEmpty(languageTextItem.OtherValue))
        {
            return new TLangPackStringDeleted
            {
                Key = languageTextItem.Key
            };
        }

        return new TLangPackStringPluralized
        {
            Key = languageTextItem.Key,
            ZeroValue = languageTextItem.ZeroValue,
            OneValue = languageTextItem.OneValue,
            TwoValue = languageTextItem.TwoValue,
            FewValue = languageTextItem.FewValue,
            ManyValue = languageTextItem.ManyValue,
            OtherValue = languageTextItem.OtherValue ?? string.Empty
        };
    }

    public List<ILangPackString> ToLanguageList(IEnumerable<LanguageTextItem> languageTextItems)
    {
        return languageTextItems.Select(ToLanguage).ToList();
    }
}