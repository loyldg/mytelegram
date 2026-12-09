namespace MyTelegram.Core;

public record ImportContactsRequest(long UserId, List<PhoneContact> Contacts);