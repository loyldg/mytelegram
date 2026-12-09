namespace MyTelegram.Services.Services;

public class InvokeAfterMsgItem(
    IRequestInput input,
    IObject query,
    long createdAtTicks = 0)
{
    public IRequestInput Input { get; } = input;

    public IObject Query { get; } = query;

    public long CreatedAtTicks { get; } = createdAtTicks == 0 ? Environment.TickCount64 : createdAtTicks;
}