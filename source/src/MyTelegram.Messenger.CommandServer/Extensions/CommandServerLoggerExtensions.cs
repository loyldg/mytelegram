using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class CommandServerLoggerExtensions
{
    [LoggerMessage(LogLevel.Error, "Failed to delete the account. UserId: {UserId}", EventName = "AccountDeletionFailed")]
    public static partial void AccountDeletionFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Information, "Due account deletions processed. Count: {Count}", EventName = "DueAccountDeletionsProcessed")]
    public static partial void DueAccountDeletionsProcessed(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to apply the pending star rating. UserId: {UserId}", EventName = "PendingStarRatingApplyFailed")]
    public static partial void PendingStarRatingApplyFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Information, "Pending star ratings applied. UserCount: {Count}", EventName = "PendingStarRatingsApplied")]
    public static partial void PendingStarRatingsApplied(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "Expired stories loaded. Count: {Count}", EventName = "ExpiredStoriesLoaded")]
    public static partial void ExpiredStoriesLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to load expired stories", EventName = "ExpiredStoriesLoadFailed")]
    public static partial void ExpiredStoriesLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "Auto delete messages added to the queue. Count: {Count}", EventName = "AutoDeleteMessagesQueued")]
    public static partial void AutoDeleteMessagesQueued(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to load auto delete messages", EventName = "AutoDeleteMessagesLoadFailed")]
    public static partial void AutoDeleteMessagesLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "Bot command response processor started", EventName = "BotCommandResponseProcessorStarted")]
    public static partial void BotCommandResponseProcessorStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Saving channel message views filter data", EventName = "SavingChannelMessageViewsFilterData")]
    public static partial void SavingChannelMessageViewsFilterData(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Channel message views filter data saved", EventName = "ChannelMessageViewsFilterDataSaved")]
    public static partial void ChannelMessageViewsFilterDataSaved(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Data processor started", EventName = "DataProcessorStarted")]
    public static partial void DataProcessorStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Expired star gift offers loaded. Count: {Count}", EventName = "ExpiredStarGiftOffersLoaded")]
    public static partial void ExpiredStarGiftOffersLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "Expired star gift offer refunded. UserId: {UserId}, Amount: {Amount}, TransactionId: {TransactionId}", EventName = "ExpiredStarGiftOfferRefunded")]
    public static partial void ExpiredStarGiftOfferRefunded(this Microsoft.Extensions.Logging.ILogger logger, long userId, long amount, string? transactionId);

    [LoggerMessage(LogLevel.Error, "Failed to refund the expired star gift offer. UserId: {UserId}, TransactionId: {TransactionId}", EventName = "ExpiredStarGiftOfferRefundFailed")]
    public static partial void ExpiredStarGiftOfferRefundFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, string? transactionId);

    [LoggerMessage(LogLevel.Error, "Failed to process expired star gift offers", EventName = "ExpiredStarGiftOffersProcessFailed")]
    public static partial void ExpiredStarGiftOffersProcessFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Failed to process the giveaway. Step: {Step}, GiveawayId: {GiveawayId}", EventName = "GiveawayProcessFailed")]
    public static partial void GiveawayProcessFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? step, long giveawayId);

    [LoggerMessage(LogLevel.Information, "Giveaways processed. Step: {Step}, Count: {Count}", EventName = "GiveawaysProcessed")]
    public static partial void GiveawaysProcessed(this Microsoft.Extensions.Logging.ILogger logger, string? step, int count);

    [LoggerMessage(LogLevel.Error, "Failed to load giveaways. Step: {Step}", EventName = "GiveawaysLoadFailed")]
    public static partial void GiveawaysLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? step);

    [LoggerMessage(LogLevel.Information, "Command server starting...", EventName = "CommandServerStarting")]
    public static partial void CommandServerStarting(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Command server started", EventName = "CommandServerStarted")]
    public static partial void CommandServerStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Object message sender service started", EventName = "CommandObjectMessageSenderStarted")]
    public static partial void CommandObjectMessageSenderStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Channel already deleted, skip transferring the ownership. ChannelId: {ChannelId}", EventName = "ChannelAlreadyDeletedSkipOwnershipTransfer")]
    public static partial void ChannelAlreadyDeletedSkipOwnershipTransfer(this Microsoft.Extensions.Logging.ILogger logger, long channelId);

    [LoggerMessage(LogLevel.Information, "Channel ownership transferred. ChannelId: {ChannelId}, OldUserId: {OldUserId}, NewUserId: {NewUserId}", EventName = "ChannelOwnershipTransferred")]
    public static partial void ChannelOwnershipTransferred(this Microsoft.Extensions.Logging.ILogger logger, long channelId, long oldUserId, long? newUserId);

    [LoggerMessage(LogLevel.Error, "Failed to process pending actions", EventName = "PendingActionsProcessFailed")]
    public static partial void PendingActionsProcessFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Failed to load pending actions", EventName = "PendingActionsLoadFailed")]
    public static partial void PendingActionsLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Periodic worker failed. Worker: {Worker}", EventName = "PeriodicWorkerFailed")]
    public static partial void PeriodicWorkerFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? worker);

    [LoggerMessage(LogLevel.Error, "Durable saga recovery sweep failed", EventName = "DurableSagaRecoverySweepFailed")]
    public static partial void DurableSagaRecoverySweepFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Durable saga {SagaType} ({SagaId}) remained in-flight after {Attempts} recovery scans and was marked Failed. Version={Version}, PendingCommands=[{PendingCommands}], LastError={LastError}", EventName = "DurableSagaMarkedFailed")]
    public static partial void DurableSagaMarkedFailed(this Microsoft.Extensions.Logging.ILogger logger, string? sagaType, string? sagaId, int attempts, int version, string? pendingCommands, string? lastError);

    [LoggerMessage(LogLevel.Warning, "Detected stale in-flight durable saga {SagaType} ({SagaId}), scan={Attempt}/{MaxAttempts}, Version={Version}, PendingCommands=[{PendingCommands}], LastError={LastError}", EventName = "DetectedStaleInFlightDurableSaga")]
    public static partial void DetectedStaleInFlightDurableSaga(this Microsoft.Extensions.Logging.ILogger logger, string? sagaType, string? sagaId, int attempt, int maxAttempts, int version, string? pendingCommands, string? lastError);

    [LoggerMessage(LogLevel.Information, "Scheduled messages loaded. Count: {Count}", EventName = "ScheduledMessagesLoaded")]
    public static partial void ScheduledMessagesLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to load scheduled messages", EventName = "ScheduledMessagesLoadFailed")]
    public static partial void ScheduledMessagesLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "Due stars subscriptions loaded. Count: {Count}", EventName = "DueStarsSubscriptionsLoaded")]
    public static partial void DueStarsSubscriptionsLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to process the stars subscription. UserId: {UserId}, PeerId: {PeerId}, SubscriptionId: {SubscriptionId}", EventName = "StarsSubscriptionProcessFailed")]
    public static partial void StarsSubscriptionProcessFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, long peerId, string? subscriptionId);

    [LoggerMessage(LogLevel.Information, "Stars subscription renewal skipped. SubscriptionId: {SubscriptionId}, Reason: {Message}", EventName = "StarsSubscriptionRenewalSkipped")]
    public static partial void StarsSubscriptionRenewalSkipped(this Microsoft.Extensions.Logging.ILogger logger, string? subscriptionId, string? message);

    [LoggerMessage(LogLevel.Information, "Stars balance is too low to renew the subscription. SubscriptionId: {SubscriptionId}, UserId: {UserId}, Amount: {Amount}", EventName = "StarsSubscriptionRenewalBalanceTooLow")]
    public static partial void StarsSubscriptionRenewalBalanceTooLow(this Microsoft.Extensions.Logging.ILogger logger, string? subscriptionId, long userId, long amount);

    [LoggerMessage(LogLevel.Warning, "Failed to renew the stars subscription. SubscriptionId: {SubscriptionId}, Error: {Error}", EventName = "StarsSubscriptionRenewalFailed")]
    public static partial void StarsSubscriptionRenewalFailed(this Microsoft.Extensions.Logging.ILogger logger, string? subscriptionId, string? error);

    [LoggerMessage(LogLevel.Information, "Stars subscription renewed. SubscriptionId: {SubscriptionId}, UserId: {UserId}, UntilDate: {UntilDate}", EventName = "StarsSubscriptionRenewed")]
    public static partial void StarsSubscriptionRenewed(this Microsoft.Extensions.Logging.ILogger logger, string? subscriptionId, long userId, int untilDate);

    [LoggerMessage(LogLevel.Information, "Stars subscription expired. SubscriptionId: {SubscriptionId}, UserId: {UserId}, MissingBalance: {MissingBalance}", EventName = "StarsSubscriptionExpired")]
    public static partial void StarsSubscriptionExpired(this Microsoft.Extensions.Logging.ILogger logger, string? subscriptionId, long userId, bool missingBalance);

    [LoggerMessage(LogLevel.Error, "Suggested post payout failed. SuggestedPostId: {SuggestedPostId}", EventName = "SuggestedPostPayoutFailed")]
    public static partial void SuggestedPostPayoutFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? suggestedPostId);

    [LoggerMessage(LogLevel.Information, "Suggested posts paid out. Count: {Count}", EventName = "SuggestedPostsPaidOut")]
    public static partial void SuggestedPostsPaidOut(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to load suggested posts for payout", EventName = "SuggestedPostsForPayoutLoadFailed")]
    public static partial void SuggestedPostsForPayoutLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "User bot verification expired. UserId: {UserId}", EventName = "UserBotVerificationExpired")]
    public static partial void UserBotVerificationExpired(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Information, "Users with expired bot verification loaded. Count: {Count}", EventName = "ExpiredBotVerificationUsersLoaded")]
    public static partial void ExpiredBotVerificationUsersLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "Channel bot verification expired. ChannelId: {ChannelId}", EventName = "ChannelBotVerificationExpired")]
    public static partial void ChannelBotVerificationExpired(this Microsoft.Extensions.Logging.ILogger logger, long channelId);

    [LoggerMessage(LogLevel.Information, "Channels with expired bot verification loaded. Count: {Count}", EventName = "ExpiredBotVerificationChannelsLoaded")]
    public static partial void ExpiredBotVerificationChannelsLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "User premium expired. UserId: {UserId}", EventName = "UserPremiumExpired")]
    public static partial void UserPremiumExpired(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Information, "Users with expired premium loaded. Count: {Count}", EventName = "ExpiredPremiumUsersLoaded")]
    public static partial void ExpiredPremiumUsersLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "Processing the domain event is slow. DomainEvent: {DomainEvent}, ElapsedMs: {Timespan}, ReqMsgId: {ReqMsgId}", EventName = "SlowDomainEventProcessing")]
    public static partial void SlowDomainEventProcessing(this Microsoft.Extensions.Logging.ILogger logger, string? domainEvent, long timespan, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Failed to time out the phone call. CallId: {CallId}", EventName = "PhoneCallTimeoutFailed")]
    public static partial void PhoneCallTimeoutFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long callId);

    [LoggerMessage(LogLevel.Information, "Login code sent. PhoneNumber: {PhoneNumber}", EventName = "AppCodeSent")]
    public static partial void AppCodeSent(this Microsoft.Extensions.Logging.ILogger logger, string? phoneNumber);

    [LoggerMessage(LogLevel.Information, "Suggested post message deleted, refunding. SuggestedPostId: {SuggestedPostId}, PeerId: {PeerId}, MessageId: {MessageId}", EventName = "SuggestedPostMessageDeleted")]
    public static partial void SuggestedPostMessageDeleted(this Microsoft.Extensions.Logging.ILogger logger, string? suggestedPostId, long peerId, int messageId);

    [LoggerMessage(LogLevel.Warning, "Pending suggested post transaction not found. UserId: {UserId}, ChannelId: {ChannelId}, MessageId: {MessageId}", EventName = "PendingSuggestedPostTransactionNotFound")]
    public static partial void PendingSuggestedPostTransactionNotFound(this Microsoft.Extensions.Logging.ILogger logger, long userId, long channelId, int messageId);

    [LoggerMessage(LogLevel.Information, "Channel member status updated. UserId: {UserId}, ChannelId: {ChannelId}", EventName = "ChannelMemberStatusUpdated")]
    public static partial void ChannelMemberStatusUpdated(this Microsoft.Extensions.Logging.ILogger logger, long userId, long channelId);

    [LoggerMessage(LogLevel.Error, "Failed to add domain events to the update outbox. Count: {Count}", EventName = "UpdateOutboxAddFailed")]
    public static partial void UpdateOutboxAddFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, int count);

    [LoggerMessage(LogLevel.Debug, "Giveaway is not drawable. GiveawayId: {GiveawayId}", EventName = "GiveawayNotDrawable")]
    public static partial void GiveawayNotDrawable(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long giveawayId);

    [LoggerMessage(LogLevel.Information, "New user created, the phone number prefix is not '888', skipping referral processing", EventName = "ReferralPhonePrefixMismatch")]
    public static partial void ReferralPhonePrefixMismatch(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Error, "Aggregate commit failed for {AggregateType} id={AggregateId} version={Version}", EventName = "AggregateCommitFailed")]
    public static partial void AggregateCommitFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? aggregateType, string? aggregateId, int version);

    [LoggerMessage(LogLevel.Error, "Post-commit event publish failed for {AggregateType} id={AggregateId} events={EventCount}; attempting outbox fallback", EventName = "PostCommitEventPublishFailed")]
    public static partial void PostCommitEventPublishFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? aggregateType, string? aggregateId, int eventCount);

    [LoggerMessage(LogLevel.Warning, "Persisted {Count} committed domain events for {AggregateType} id={AggregateId} to update outbox after publish failure", EventName = "CommittedEventsPersistedToOutbox")]
    public static partial void CommittedEventsPersistedToOutbox(this Microsoft.Extensions.Logging.ILogger logger, int count, string? aggregateType, string? aggregateId);

    [LoggerMessage(LogLevel.Critical, "Failed to persist fallback outbox records for {AggregateType} id={AggregateId} after publish failure", EventName = "FallbackOutboxPersistFailed")]
    public static partial void FallbackOutboxPersistFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? aggregateType, string? aggregateId);

    [LoggerMessage(LogLevel.Information, "Scheduled messages added to the queue. UserId: {UserId}, ToPeer: {ToPeer}, MessageIds: {MessageIds}, DelaySeconds: {Delay}", EventName = "ScheduledMessagesQueued")]
    public static partial void ScheduledMessagesQueued(this Microsoft.Extensions.Logging.ILogger logger, long userId, Peer? toPeer, List<int>? messageIds, int delay);

    [LoggerMessage(LogLevel.Error, "Failed to send scheduled messages. UserId: {UserId}, ToPeer: {ToPeer}, MessageIds: {MessageIds}", EventName = "ScheduledMessagesSendFailed")]
    public static partial void ScheduledMessagesSendFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, Peer? toPeer, List<int>? messageIds);

    [LoggerMessage(LogLevel.Information, "All peer link requests toggled. CommunityId: {CommunityId}, Count: {Count}", EventName = "AllPeerLinkRequestsToggled")]
    public static partial void AllPeerLinkRequestsToggled(this Microsoft.Extensions.Logging.ILogger logger, long communityId, int count);

    [LoggerMessage(LogLevel.Information, "Channel deleted, refunding the suggested post. SuggestedPostId: {SuggestedPostId}, ChannelId: {ChannelId}", EventName = "SuggestedPostChannelDeletedRefunding")]
    public static partial void SuggestedPostChannelDeletedRefunding(this Microsoft.Extensions.Logging.ILogger logger, string? suggestedPostId, long channelId);
}
