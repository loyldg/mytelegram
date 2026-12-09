namespace MyTelegram.Messenger.Services.Impl;

public class ImportContactsDataProcessor(ICommandBus commandBus, ILogger<ImportContactsDataProcessor> logger) : IDataProcessor<ImportContactsRequest>
{
    public async Task ProcessAsync(ImportContactsRequest data, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        foreach (var phoneContact in data.Contacts)
        {
            var command = new ImportSingleContactCommand(ImportedContactId.Create(data.UserId, phoneContact.Phone),
                RequestInfo.Empty with
                {
                    UserId = data.UserId,
                    ReqMsgId = Random.Shared.NextInt64(),
                    RequestId = Guid.NewGuid()
                },
                data.UserId,
                phoneContact
            );

            await commandBus.PublishAsync(command);

            if (phoneContact.UserId > 0)
            {
                var addContactCommand = new CreateContactCommand(ContactId.Create(data.UserId, phoneContact.UserId),
                        data.UserId,
                        phoneContact.UserId,
                        phoneContact.Phone,
                        phoneContact.FirstName,
                        phoneContact.LastName,
                        false,
                        phoneContact.Note)
                    ;
                await commandBus.PublishAsync(addContactCommand);
            }
        }
        sw.Stop();
        logger.ContactsImported(data.UserId, sw.ElapsedMilliseconds);
    }
}
