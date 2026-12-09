namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IDocumentConverter : ILayeredConverter
{
    TDocument ToDocument(IDocumentReadModel documentReadModel);
}