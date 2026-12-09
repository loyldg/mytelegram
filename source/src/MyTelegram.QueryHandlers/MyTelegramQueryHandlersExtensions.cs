namespace MyTelegram.QueryHandlers;

public static class MyTelegramQueryHandlersExtensions
{
    public static IEventFlowOptions AddMyTelegramQueryHandlers(this IEventFlowOptions options)
    {
        return options.AddQueryHandlers(typeof(MyTelegramQueryHandlersExtensions).Assembly);
    }
}
