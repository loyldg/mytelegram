namespace MyTelegram.Messenger.Services.Impl;
public partial class AppConfigHelper : IAppConfigHelper, ISingletonDependency
{
    public AppConfigHelper()
    {
        GetAppConfig();
    }

    public int GetAppConfigHash()
    {
        return _hash;
    }

    private void AddCustomConfig()
    {
        SetConfig("stars_paid_messages_available", new TJsonBool { Value = true });
        SetConfig("stars_paid_message_amount_max", new TJsonNumber { Value = 10000 });
        SetConfig("hidden_members_group_size_min", new TJsonNumber { Value = 10 });

        SetConfig("settings_display_passkeys", new TJsonBool { Value = false });
        SetConfig("ios_display_passkeys", new TJsonBool { Value = false });

        // Disable Money (Wallet), News, and Stories
        SetConfig("wallet_available", new TJsonBool { Value = false });
        SetConfig("news_feed", new TJsonString { Value = "disabled" });
        SetConfig("stories_posting", new TJsonString { Value = "disabled" });
        SetConfig("stories_entities", new TJsonString { Value = "disabled" });
        SetConfig("story_expiring_limit_default", new TJsonNumber { Value = 0 });
        SetConfig("story_expiring_limit_premium", new TJsonNumber { Value = 0 });
        SetConfig("stories_sent_weekly_limit_default", new TJsonNumber { Value = 0 });
        SetConfig("stories_sent_monthly_limit_default", new TJsonNumber { Value = 0 });

        // Bump appConfig hash so clients with cached config re-fetch
        _hash = -20708173;
    }

    private void SetConfig(string key, IJSONValue value)
    {
        var oldValue = _jsonValue?.Value.FirstOrDefault(p => p.Key == key);
        if (oldValue != null)
        {
            _jsonValue?.Value.Remove(oldValue);
        }
        _jsonValue?.Value.Add(new TJsonObjectValue
        {
            Key = key,
            Value = value
        });
    }
}