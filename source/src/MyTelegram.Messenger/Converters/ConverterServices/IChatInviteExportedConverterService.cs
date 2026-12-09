namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface IChatInviteExportedConverterService
{
    TChatInviteExported ToExportedChatInvite(IChatInviteReadModel readModel);
    TChatInviteExported ToExportedChatInvite(ChatInviteCreatedEvent source);
    TChatInviteExported ToExportedChatInvite(ChatInviteEditedEvent source, string link);
}