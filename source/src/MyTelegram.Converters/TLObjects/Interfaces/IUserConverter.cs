namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IUserConverter : ILayeredConverter
{
    TUser ToUser(IUserReadModel userReadModel);
    List<TUser> ToUserList(IEnumerable<IUserReadModel> userReadModels);
}