namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IPollConverter : ILayeredConverter
{
    IPoll ToPoll(IPollReadModel readModel, long selfUserId = 0);
    IPollResults ToPollResults(IPollReadModel pollReadModel, IList<string>? chosenOptions, long selfUserId = 0);
}