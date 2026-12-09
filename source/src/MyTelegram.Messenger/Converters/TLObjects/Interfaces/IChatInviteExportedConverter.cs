namespace MyTelegram.Messenger.Converters.TLObjects.Interfaces;
public interface IChatInviteExportedConverter : ILayeredConverter
{
    TChatInviteExported ToExportedChatInvite(IChatInviteReadModel readModel);
    TChatInviteExported ToExportedChatInvite(ChatInviteCreatedEvent source);
    TChatInviteExported ToExportedChatInvite(ChatInviteEditedEvent source);
}