using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class QueryServerLoggerExtensions
{
    [LoggerMessage(LogLevel.Information, "Bot command response processor started", EventName = "BotCommandResponseProcessorStarted")]
    public static partial void BotCommandResponseProcessorStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Data processor started", EventName = "DataProcessorStarted")]
    public static partial void DataProcessorStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Expired RPC results deleted. Count: {Count}", EventName = "ExpiredRpcResultsDeleted")]
    public static partial void ExpiredRpcResultsDeleted(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "Failed to delete expired RPC results", EventName = "ExpiredRpcResultsDeleteFailed")]
    public static partial void ExpiredRpcResultsDeleteFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "Query server starting...", EventName = "QueryServerStarting")]
    public static partial void QueryServerStarting(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Query server started", EventName = "QueryServerStarted")]
    public static partial void QueryServerStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Object message sender service started", EventName = "QueryObjectMessageSenderStarted")]
    public static partial void QueryObjectMessageSenderStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Error, "Failed to sweep pending update log holes", EventName = "UpdateLogHoleSweepFailed")]
    public static partial void UpdateLogHoleSweepFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Warning, "Failed to notify channel members after the update log hole sweep, channelId={ChannelId} pts={Pts}", EventName = "UpdateLogHoleChannelNotifyFailed")]
    public static partial void UpdateLogHoleChannelNotifyFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long channelId, int pts);

    [LoggerMessage(LogLevel.Warning, "Failed to notify the user after the update log hole sweep, userId={UserId} boxType={BoxType} pts={Pts}", EventName = "UpdateLogHoleUserNotifyFailed")]
    public static partial void UpdateLogHoleUserNotifyFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, global::MyTelegram.Messenger.Services.Interfaces.UpdateBoxType boxType, int pts);

    [LoggerMessage(LogLevel.Error, "Failed to redeliver update outbox records", EventName = "RedeliverUpdateOutboxRecordsFailed")]
    public static partial void RedeliverUpdateOutboxRecordsFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Update outbox record is a dead letter, eventId={EventId} attempts={Attempts}", EventName = "UpdateOutboxDeadLetter")]
    public static partial void UpdateOutboxDeadLetter(this Microsoft.Extensions.Logging.ILogger logger, string? eventId, int attempts);

    [LoggerMessage(LogLevel.Warning, "Redelivering the update outbox record, eventId={EventId} attempt={Attempt}", EventName = "UpdateOutboxRecordRedelivering")]
    public static partial void UpdateOutboxRecordRedelivering(this Microsoft.Extensions.Logging.ILogger logger, string? eventId, int attempt);

    [LoggerMessage(LogLevel.Warning, "Cannot find cached channel info. ChannelId: {ChannelId}", EventName = "CachedChannelInfoNotFound")]
    public static partial void CachedChannelInfoNotFound(this Microsoft.Extensions.Logging.ILogger logger, long channelId);

    [LoggerMessage(LogLevel.Debug, "Outbox message sent. ElapsedMs: {Time}, UserId: {UserId}, ToPeerId: {ToPeerId}, ReqMsgId: {ReqMsgId}, InvokeAfterMsgId: {InvokeAfterMsgId}", EventName = "OutboxMessageSent")]
    public static partial void OutboxMessageSent(this Microsoft.Extensions.Logging.ILogger logger, long time, long userId, long toPeerId, long reqMsgId, long invokeAfterMsgId);

    [LoggerMessage(LogLevel.Error, "Failed to handle the successful login. UserId: {UserId}, PermAuthKeyId: {PermAuthKeyId}", EventName = "HandleLoginSuccessFailed")]
    public static partial void HandleLoginSuccessFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, long permAuthKeyId);

    [LoggerMessage(LogLevel.Error, "User has a cloud password but the UserPasswordReadModel is missing, the read model should be rebuilt. UserId: {UserId}", EventName = "UserPasswordReadModelMissing")]
    public static partial void UserPasswordReadModelMissing(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Warning, "User has HasPassword=true but no cloud password data, repairing the password state. UserId: {UserId}", EventName = "UserPasswordStateRepairing")]
    public static partial void UserPasswordStateRepairing(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Error, "User has a cloud password but the UserPasswordReadModel is missing during QR login. UserId: {UserId}", EventName = "UserPasswordReadModelMissingOnQrLogin")]
    public static partial void UserPasswordReadModelMissingOnQrLogin(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Debug, "Story item created. Item: {@Item}", EventName = "StoryItemCreated")]
    public static partial void StoryItemCreated(this Microsoft.Extensions.Logging.ILogger logger, TStoryItem? item);

    [LoggerMessage(LogLevel.Information, "Processing the domain event is slow. DomainEvent: {DomainEvent}, ElapsedMs: {Timespan}, ReqMsgId: {ReqMsgId}", EventName = "SlowDistributedDomainEvent")]
    public static partial void SlowDistributedDomainEvent(this Microsoft.Extensions.Logging.ILogger logger, string? domainEvent, long timespan, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Duplicate command received. UserId: {UserId}, ReqMsgId: {ReqMsgId}", EventName = "DuplicateCommandReceived")]
    public static partial void DuplicateCommandReceived(this Microsoft.Extensions.Logging.ILogger logger, long userId, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Cannot find the RPC result of the duplicate command. UserId: {UserId}, ReqMsgId: {ReqMsgId}", EventName = "DuplicateCommandRpcResultNotFound")]
    public static partial void DuplicateCommandRpcResultNotFound(this Microsoft.Extensions.Logging.ILogger logger, long userId, long reqMsgId);

    [LoggerMessage(LogLevel.Debug, "User is online. UserId: {UserId}, TempAuthKeyId: {TempAuthKeyId}, PermAuthKeyId: {PermAuthKeyId}", EventName = "UserOnline")]
    public static partial void UserOnline(this Microsoft.Extensions.Logging.ILogger logger, long userId, long tempAuthKeyId, long permAuthKeyId);

    [LoggerMessage(LogLevel.Error, "Failed to dispatch the domain event. DomainEvent: {DomainEvent}, EventId: {EventId}, AggregateId: {AggregateId}, UserId: {UserId}, ReqMsgId: {ReqMsgId}", EventName = "DomainEventDispatchFailed")]
    public static partial void DomainEventDispatchFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? domainEvent, string? eventId, string aggregateId, long userId, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Update log entries of the domain event were not written, it stays in the outbox. DomainEvent: {DomainEvent}, EventId: {EventId}", EventName = "UpdateLogEntriesNotWritten")]
    public static partial void UpdateLogEntriesNotWritten(this Microsoft.Extensions.Logging.ILogger logger, string? domainEvent, string? eventId);

    [LoggerMessage(LogLevel.Information, "Processing the domain event is slow. DomainEvent: {DomainEvent}, ElapsedMs: {Timespan}", EventName = "SlowDomainEventDispatch")]
    public static partial void SlowDomainEventDispatch(this Microsoft.Extensions.Logging.ILogger logger, string? domainEvent, long timespan);

    [LoggerMessage(LogLevel.Information, "Guest bot summoned. BotUserId: {BotUserId}, UserId: {UserId}, ChannelId: {ChannelId}, QueryId: {QueryId}", EventName = "GuestBotSummoned")]
    public static partial void GuestBotSummoned(this Microsoft.Extensions.Logging.ILogger logger, long botUserId, long userId, long channelId, long queryId);


    [LoggerMessage(LogLevel.Debug, "Failed to dispatch the domain event, the exception was logged by the subscriber. DomainEvent: {DomainEvent}, EventId: {EventId}, AggregateId: {AggregateId}, UserId: {UserId}, ReqMsgId: {ReqMsgId}", EventName = "DomainEventDispatchFailedAlreadyLogged")]
    public static partial void DomainEventDispatchFailedAlreadyLogged(this Microsoft.Extensions.Logging.ILogger logger, string? domainEvent, string? eventId, string aggregateId, long userId, long reqMsgId);

    // A wrong code typed by the user is an expected client error
    [LoggerMessage(LogLevel.Information, "Invalid phone code. UserId: {UserId}, AuthKeyId: {AuthKeyId}, ReqMsgId: {ReqMsgId}", EventName = "InvalidPhoneCode")]
    public static partial void InvalidPhoneCode(this Microsoft.Extensions.Logging.ILogger logger, long userId, long authKeyId, long reqMsgId);

    [LoggerMessage(LogLevel.Information, "Invalid confirm phone code. UserId: {UserId}, AuthKeyId: {AuthKeyId}, ReqMsgId: {ReqMsgId}", EventName = "InvalidConfirmPhoneCode")]
    public static partial void InvalidConfirmPhoneCode(this Microsoft.Extensions.Logging.ILogger logger, long userId, long authKeyId, long reqMsgId);

    [LoggerMessage(LogLevel.Debug, "Group call participant edited. Participant: {@Participant}", EventName = "GroupCallParticipantEdited")]
    public static partial void GroupCallParticipantEdited(this Microsoft.Extensions.Logging.ILogger logger, object? participant);

    [LoggerMessage(LogLevel.Debug, "Group call participant joined. Participant: {@Participant}", EventName = "GroupCallParticipantJoined")]
    public static partial void GroupCallParticipantJoined(this Microsoft.Extensions.Logging.ILogger logger, object? participant);

    [LoggerMessage(LogLevel.Warning, "Group call does not exist. GroupCallId: {GroupCallId}", EventName = "GroupCallNotFound")]
    public static partial void GroupCallNotFound(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId);

    [LoggerMessage(LogLevel.Warning, "Group call participant does not exist. ChannelId: {ChannelId}, GroupCallId: {GroupCallId}", EventName = "GroupCallParticipantNotFound")]
    public static partial void GroupCallParticipantNotFound(this Microsoft.Extensions.Logging.ILogger logger, long channelId, long groupCallId);

    [LoggerMessage(LogLevel.Debug, "Conference block broadcast. GroupCallId: {GroupCallId}, SubChainId: {SubChainId}, Height: {Height}, FromUserId: {UserId}", EventName = "ConferenceBlockBroadcast")]
    public static partial void ConferenceBlockBroadcast(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, int subChainId, int height, long userId);

    [LoggerMessage(LogLevel.Warning, "Failed to deserialize the conference block. GroupCallId: {GroupCallId}", EventName = "ConferenceBlockDeserializationFailed")]
    public static partial void ConferenceBlockDeserializationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long groupCallId);

    [LoggerMessage(LogLevel.Information, "Conference participants removed. GroupCallId: {GroupCallId}, ByUserId: {UserId}, RemovedUserIds: {@RemovedUserIds}", EventName = "ConferenceParticipantsRemoved")]
    public static partial void ConferenceParticipantsRemoved(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, object? removedUserIds);

    [LoggerMessage(LogLevel.Warning, "Device info for the QR login request not found. PermAuthKeyId: {PermAuthKeyId}", EventName = "QrLoginDeviceInfoNotFound")]
    public static partial void QrLoginDeviceInfoNotFound(this Microsoft.Extensions.Logging.ILogger logger, long permAuthKeyId);

    [LoggerMessage(LogLevel.Debug, "User signed up. UserId: {UserId}, PhoneNumber: {PhoneNumber}, TempAuthKeyId: {TempAuthKeyId}, PermAuthKeyId: {PermAuthKeyId}", EventName = "UserSignedUp")]
    public static partial void UserSignedUp(this Microsoft.Extensions.Logging.ILogger logger, long userId, string? phoneNumber, long tempAuthKeyId, long permAuthKeyId);

    [LoggerMessage(LogLevel.Information, "User created. UserId: {UserId}, PhoneNumber: {PhoneNumber}", EventName = "UserCreated")]
    public static partial void UserCreated(this Microsoft.Extensions.Logging.ILogger logger, long userId, string? phoneNumber);
}
