using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class MessengerLoggerExtensions
{
    [LoggerMessage(LogLevel.Error, "Could not fetch the FIDO metadata. Url: {Url}", EventName = "FidoMetadataFetchFailed")]
    public static partial void FidoMetadataFetchFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? url);

    [LoggerMessage(LogLevel.Warning, "Invalid FIDO metadata BLOB value in the distributed cache. Service: {Service}", EventName = "InvalidFidoMetadataBlobInCache")]
    public static partial void InvalidFidoMetadataBlobInCache(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? service);

    [LoggerMessage(LogLevel.Information, "Takeout session finished. UserId: {UserId}, TakeoutId: {TakeoutId}, Success: {Success}, DurationSeconds: {DurationSeconds}", EventName = "TakeoutSessionFinished")]
    public static partial void TakeoutSessionFinished(this Microsoft.Extensions.Logging.ILogger logger, long userId, long takeoutId, bool success, long durationSeconds);

    [LoggerMessage(LogLevel.Warning, "Passkey registration verification failed. UserId: {UserId}", EventName = "PasskeyRegistrationVerificationFailed")]
    public static partial void PasskeyRegistrationVerificationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Information, "Peer reported. Peer: {Peer}, Reason: {Reason}", EventName = "PeerReported")]
    public static partial void PeerReported(this Microsoft.Extensions.Logging.ILogger logger, IInputPeer? peer, IReportReason? reason);

    [LoggerMessage(LogLevel.Information, "Profile photo reported. Peer: {Peer}, PhotoId: {PhotoId}, Reason: {Reason}", EventName = "ProfilePhotoReported")]
    public static partial void ProfilePhotoReported(this Microsoft.Extensions.Logging.ILogger logger, IInputPeer? peer, long? photoId, IReportReason? reason);

    [LoggerMessage(LogLevel.Information, "Authorization to reset not found. UserId: {UserId}, Hash: {Hash}", EventName = "AuthorizationToResetNotFound")]
    public static partial void AuthorizationToResetNotFound(this Microsoft.Extensions.Logging.ILogger logger, long userId, long hash);

    [LoggerMessage(LogLevel.Information, "Web authorization to reset not found. UserId: {UserId}, Hash: {Hash}", EventName = "WebAuthorizationToResetNotFound")]
    public static partial void WebAuthorizationToResetNotFound(this Microsoft.Extensions.Logging.ILogger logger, long userId, long hash);

    [LoggerMessage(LogLevel.Debug, "Saving auto-download settings. Request: {@Data}", EventName = "AutoDownloadSettingsSaving")]
    public static partial void AutoDownloadSettingsSaving(this Microsoft.Extensions.Logging.ILogger logger, RequestSaveAutoDownloadSettings? data);

    [LoggerMessage(LogLevel.Debug, "Saving auto-save settings. Request: {@Data}", EventName = "AutoSaveSettingsSaving")]
    public static partial void AutoSaveSettingsSaving(this Microsoft.Extensions.Logging.ILogger logger, RequestSaveAutoSaveSettings? data);

    [LoggerMessage(LogLevel.Information, "Cached passkey login challenge not found. PermAuthKeyId: {PermAuthKeyId}", EventName = "CachedPasskeyLoginChallengeNotFound")]
    public static partial void CachedPasskeyLoginChallengeNotFound(this Microsoft.Extensions.Logging.ILogger logger, long permAuthKeyId);

    [LoggerMessage(LogLevel.Warning, "Passkey login verification failed. UserId: {UserId}", EventName = "PasskeyLoginVerificationFailed")]
    public static partial void PasskeyLoginVerificationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Warning, "Restricted entity accessed. Entity: {Value}, Reason: {Reason}", EventName = "RestrictedEntityAccessed")]
    public static partial void RestrictedEntityAccessed(this Microsoft.Extensions.Logging.ILogger logger, string? value, string? reason);

    [LoggerMessage(LogLevel.Warning, "A deleted or frozen account requested a login code. PhoneNumber: {PhoneNumber}", EventName = "DeletedOrFrozenAccountSendCode")]
    public static partial void DeletedOrFrozenAccountSendCode(this Microsoft.Extensions.Logging.ILogger logger, string? phoneNumber);

    [LoggerMessage(LogLevel.Warning, "Registration limit exceeded for the IP address. IpAddress: {IpAddress}, RegistrationCount: {RegistrationCount}, MaxRegistrationCount: {MaxRegistrationCount}", EventName = "RegistrationLimitExceededForIp")]
    public static partial void RegistrationLimitExceededForIp(this Microsoft.Extensions.Logging.ILogger logger, string? ipAddress, int registrationCount, int maxRegistrationCount);

    [LoggerMessage(LogLevel.Warning, "Too many login codes sent to the phone number. PhoneNumber: {PhoneNumber}, Count: {Count}", EventName = "TooManyLoginCodesSentToPhone")]
    public static partial void TooManyLoginCodesSentToPhone(this Microsoft.Extensions.Logging.ILogger logger, string? phoneNumber, int count);

    [LoggerMessage(LogLevel.Information, "Phone number is not registered, sign up is required. PhoneNumber: {PhoneNumber}", EventName = "PhoneNumberNotRegistered")]
    public static partial void PhoneNumberNotRegistered(this Microsoft.Extensions.Logging.ILogger logger, string? phoneNumber);

    [LoggerMessage(LogLevel.Information, "Mini app custom method timed out. QueryId: {QueryId}, BotUserId: {BotUserId}, CustomMethod: {CustomMethod}", EventName = "MiniAppCustomMethodTimedOut")]
    public static partial void MiniAppCustomMethodTimedOut(this Microsoft.Extensions.Logging.ILogger logger, long queryId, long botUserId, string? customMethod);

    [LoggerMessage(LogLevel.Information, "Dialog does not exist. UserId: {UserId}, ToPeer: {ToPeer}", EventName = "DialogNotFound")]
    public static partial void DialogNotFound(this Microsoft.Extensions.Logging.ILogger logger, long userId, Peer? toPeer);

    [LoggerMessage(LogLevel.Debug, "Reporting messages. Request: {@Data}", EventName = "MessagesReporting")]
    public static partial void MessagesReporting(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Ephemeral.RequestReportMessage? data);

    [LoggerMessage(LogLevel.Debug, "gzip_packed request. ObjectId: {ObjectId:x8}, HandlerName: {HandlerName}", EventName = "GzipPackedRequest")]
    public static partial void GzipPackedRequest(this Microsoft.Extensions.Logging.ILogger logger, uint objectId, string? handlerName);

    [LoggerMessage(LogLevel.Information, "Handling messages.acceptUrlAuth. Url: {Url}", EventName = "AcceptUrlAuthHandling")]
    public static partial void AcceptUrlAuthHandling(this Microsoft.Extensions.Logging.ILogger logger, string? url);

    [LoggerMessage(LogLevel.Information, "URL authorization accepted", EventName = "UrlAuthAccepted")]
    public static partial void UrlAuthAccepted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Information, "Handling messages.declineUrlAuth. Url: {Url}", EventName = "DeclineUrlAuthHandling")]
    public static partial void DeclineUrlAuthHandling(this Microsoft.Extensions.Logging.ILogger logger, string? url);

    [LoggerMessage(LogLevel.Information, "Bot callback query timed out. QueryId: {QueryId}, BotUserId: {BotUserId}", EventName = "BotCallbackQueryTimedOut")]
    public static partial void BotCallbackQueryTimedOut(this Microsoft.Extensions.Logging.ILogger logger, long queryId, long botUserId);

    [LoggerMessage(LogLevel.Information, "Handling messages.requestUrlAuth. Url: {Url}", EventName = "RequestUrlAuthHandling")]
    public static partial void RequestUrlAuthHandling(this Microsoft.Extensions.Logging.ILogger logger, string? url);

    [LoggerMessage(LogLevel.Warning, "Failed to send the paid reaction, stars are refunded. UserId: {UserId}, Count: {Count}", EventName = "SendPaidReactionFailed")]
    public static partial void SendPaidReactionFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, int count, long userId);

    [LoggerMessage(LogLevel.Information, "Late bot callback answer ignored. QueryId: {QueryId}, BotUserId: {BotUserId}", EventName = "LateBotCallbackAnswerIgnored")]
    public static partial void LateBotCallbackAnswerIgnored(this Microsoft.Extensions.Logging.ILogger logger, long queryId, long botUserId);

    [LoggerMessage(LogLevel.Debug, "Items translated. UserId: {UserId}, Count: {Count}, ToLang: {ToLang}, ElapsedMs: {ElapsedMs}", EventName = "ItemsTranslated")]
    public static partial void ItemsTranslated(this Microsoft.Extensions.Logging.ILogger logger, int count, long userId, string? toLang, long elapsedMs);

    [LoggerMessage(LogLevel.Debug, "msgs_state_req received. UserId: {UserId}, MsgIds: {@Ids}", EventName = "MsgsStateRequested")]
    public static partial void MsgsStateRequested(this Microsoft.Extensions.Logging.ILogger logger, long userId, TVector<long>? ids);

    [LoggerMessage(LogLevel.Information, "Saved star gift crafted. Slug: {Slug}, GiftId: {GiftId}", EventName = "SavedStarGiftCrafted")]
    public static partial void SavedStarGiftCrafted(this Microsoft.Extensions.Logging.ILogger logger, string? slug, long giftId);

    [LoggerMessage(LogLevel.Error, "Failed to get the star gift. StarGiftId: {StarGiftId}, TransactionId: {TransactionId}", EventName = "GetStarGiftFailed")]
    public static partial void GetStarGiftFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long? starGiftId, string? transactionId);

    [LoggerMessage(LogLevel.Debug, "Handling payments.resolveStarGiftOffer. Request: {@Data}", EventName = "ResolveStarGiftOfferHandling")]
    public static partial void ResolveStarGiftOfferHandling(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Payments.RequestResolveStarGiftOffer? data);

    [LoggerMessage(LogLevel.Debug, "Handling payments.sendStarGiftOffer. Request: {@Data}", EventName = "SendStarGiftOfferHandling")]
    public static partial void SendStarGiftOfferHandling(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Payments.RequestSendStarGiftOffer? data);

    [LoggerMessage(LogLevel.Debug, "Checking restricted trade users. Request: {@RequestData}", EventName = "RestrictedTradeUsersChecking")]
    public static partial void RestrictedTradeUsersChecking(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Payments.RequestSendStarsForm? requestData);

    [LoggerMessage(LogLevel.Information, "Stars balance is too low. UserId: {UserId}, Amount: {Amount}", EventName = "StarsBalanceTooLow")]
    public static partial void StarsBalanceTooLow(this Microsoft.Extensions.Logging.ILogger logger, long userId, long amount);

    [LoggerMessage(LogLevel.Warning, "Failed to purchase the paid media, stars are refunded. UserId: {UserId}, ChannelId: {ChannelId}, MsgId: {MsgId}, Amount: {Amount}, Error: {Error}", EventName = "PaidMediaPurchaseFailed")]
    public static partial void PaidMediaPurchaseFailed(this Microsoft.Extensions.Logging.ILogger logger, long userId, long channelId, int msgId, long amount, string error);

    [LoggerMessage(LogLevel.Information, "Stars balance is too low. UserId: {UserId}, Amount: {Amount}", EventName = "StarsBalanceTooLowForGift")]
    public static partial void StarsBalanceTooLowForGift(this Microsoft.Extensions.Logging.ILogger logger, long userId, int amount);

    [LoggerMessage(LogLevel.Warning, "Failed to deliver gift codes, stars are refunded. UserId: {UserId}, Amount: {Amount}, Error: {Error}", EventName = "GiftCodesDeliveryFailed")]
    public static partial void GiftCodesDeliveryFailed(this Microsoft.Extensions.Logging.ILogger logger, long userId, long amount, string error);

    [LoggerMessage(LogLevel.Warning, "Failed to create the giveaway, stars are refunded. UserId: {UserId}, Amount: {Amount}, Error: {Error}", EventName = "GiveawayCreationFailed")]
    public static partial void GiveawayCreationFailed(this Microsoft.Extensions.Logging.ILogger logger, long userId, long amount, string error);

    [LoggerMessage(LogLevel.Debug, "Updating the star gift price. Request: {@Data}", EventName = "StarGiftPriceUpdating")]
    public static partial void StarGiftPriceUpdating(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Payments.RequestUpdateStarGiftPrice? data);

    [LoggerMessage(LogLevel.Debug, "Upgrading the star gift. Request: {@Data}", EventName = "StarGiftUpgrading")]
    public static partial void StarGiftUpgrading(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Payments.RequestUpgradeStarGift? data);

    [LoggerMessage(LogLevel.Information, "Creating the conference call. UserId: {UserId}, Join: {Join}, HasBlock: {HasBlock}", EventName = "ConferenceCallCreating")]
    public static partial void ConferenceCallCreating(this Microsoft.Extensions.Logging.ILogger logger, long userId, bool join, bool hasBlock);

    [LoggerMessage(LogLevel.Information, "Conference call created. GroupCallId: {GroupCallId}, CreatorUserId: {UserId}", EventName = "ConferenceCallCreated")]
    public static partial void ConferenceCallCreated(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId);

    [LoggerMessage(LogLevel.Debug, "Creating the group call. Request: {@Req}", EventName = "GroupCallCreating")]
    public static partial void GroupCallCreating(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Phone.RequestCreateGroupCall? req);

    [LoggerMessage(LogLevel.Information, "Conference call invite declined. GroupCallId: {GroupCallId}, UserId: {UserId}, MsgId: {MsgId}", EventName = "ConferenceCallInviteDeclined")]
    public static partial void ConferenceCallInviteDeclined(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, int msgId);

    [LoggerMessage(LogLevel.Warning, "Failed to remove the participant from the media server. GroupCallId: {GroupCallId}, UserId: {UserId}", EventName = "RemoveParticipantFromMediaServerFailed")]
    public static partial void RemoveParticipantFromMediaServerFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long groupCallId, long userId);

    [LoggerMessage(LogLevel.Information, "Deleting conference call participants. GroupCallId: {GroupCallId}, UserId: {UserId}, Kick: {Kick}, Ids: {@Ids}", EventName = "ConferenceCallParticipantsDeleting")]
    public static partial void ConferenceCallParticipantsDeleting(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, bool kick, List<long>? ids);

    [LoggerMessage(LogLevel.Debug, "Group call chain blocks queried. GroupCallId: {GroupCallId}, UserId: {UserId}, SubChainId: {SubChainId}, Offset: {Offset}, Limit: {Limit}, IsParticipant: {IsParticipant}, Count: {Count}, NextOffset: {NextOffset}", EventName = "GroupCallChainBlocksQueried")]
    public static partial void GroupCallChainBlocksQueried(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, int subChainId, int offset, int limit, bool isParticipant, int count, int nextOffset);

    [LoggerMessage(LogLevel.Information, "Conference call invite sent. GroupCallId: {GroupCallId}, FromUserId: {UserId}, ToUserId: {TargetUserId}", EventName = "ConferenceCallInviteSent")]
    public static partial void ConferenceCallInviteSent(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, long targetUserId);

    [LoggerMessage(LogLevel.Information, "Joining the group call. UserId: {UserId}, Call: {Call}, HasBlock: {HasBlock}", EventName = "GroupCallJoining")]
    public static partial void GroupCallJoining(this Microsoft.Extensions.Logging.ILogger logger, long userId, IInputGroupCall? call, bool hasBlock);

    [LoggerMessage(LogLevel.Debug, "Group call encrypted message relayed. GroupCallId: {GroupCallId}, FromUserId: {UserId}, Size: {Size}, ReceiverCount: {Count}", EventName = "GroupCallEncryptedMessageRelayed")]
    public static partial void GroupCallEncryptedMessageRelayed(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, int size, int count);

    [LoggerMessage(LogLevel.Debug, "Stories retrieved by id. StoryIds: {@StoryIds}", EventName = "StoriesRetrievedById")]
    public static partial void StoriesRetrievedById(this Microsoft.Extensions.Logging.ILogger logger, List<int>? storyIds);

    [LoggerMessage(LogLevel.Debug, "Reporting the story. Request: {@Data}", EventName = "StoryReporting")]
    public static partial void StoryReporting(this Microsoft.Extensions.Logging.ILogger logger, global::MyTelegram.Schema.Stories.RequestReport? data);

    [LoggerMessage(LogLevel.Debug, "Sending the story media. Media: {@Media}", EventName = "StoryMediaSending")]
    public static partial void StoryMediaSending(this Microsoft.Extensions.Logging.ILogger logger, IMessageMedia? media);

    [LoggerMessage(LogLevel.Warning, "Failed to persist the in-flight checkpoint of the durable saga. SagaType: {SagaType}, SagaId: {SagaId}", EventName = "SagaInFlightCheckpointPersistFailed")]
    public static partial void SagaInFlightCheckpointPersistFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? sagaType, string? sagaId);

    [LoggerMessage(LogLevel.Warning, "Failed to record the publish failure of the durable saga. SagaType: {SagaType}, SagaId: {SagaId}", EventName = "SagaPublishFailureRecordFailed")]
    public static partial void SagaPublishFailureRecordFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? sagaType, string? sagaId);

    [LoggerMessage(LogLevel.Warning, "Failed to update the post-publish checkpoint of the durable saga. SagaType: {SagaType}, SagaId: {SagaId}", EventName = "SagaPostPublishCheckpointUpdateFailed")]
    public static partial void SagaPostPublishCheckpointUpdateFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? sagaType, string? sagaId);

    [LoggerMessage(LogLevel.Warning, "Void unused allocation failed, box={Box} value={Value} count={Count}", EventName = "VoidUnusedAllocationFailed")]
    public static partial void VoidUnusedAllocationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, UpdateBoxKey box, long value, int count);

    [LoggerMessage(LogLevel.Error, "AI provider type is not registered. ProviderType: {ProviderType}, ProviderName: {ProviderName}", EventName = "AiProviderTypeNotRegistered")]
    public static partial void AiProviderTypeNotRegistered(this Microsoft.Extensions.Logging.ILogger logger, string? providerType, string? providerName);

    [LoggerMessage(LogLevel.Information, "Contacts loaded into memory. Count: {ContactCount}", EventName = "ContactsLoadedIntoMemory")]
    public static partial void ContactsLoadedIntoMemory(this Microsoft.Extensions.Logging.ILogger logger, int contactCount);

    [LoggerMessage(LogLevel.Information, "The total count of contacts exceeds the limit, they are not loaded into memory. MaxCount: {MaxCount}", EventName = "ContactsTooManyToLoad")]
    public static partial void ContactsTooManyToLoad(this Microsoft.Extensions.Logging.ILogger logger, int maxCount);

    [LoggerMessage(LogLevel.Information, "Blocked peers loaded into memory. Count: {BlockedPeerCount}", EventName = "BlockedPeersLoadedIntoMemory")]
    public static partial void BlockedPeersLoadedIntoMemory(this Microsoft.Extensions.Logging.ILogger logger, int blockedPeerCount);

    [LoggerMessage(LogLevel.Information, "The total count of blocked peers exceeds the limit, they are not loaded into memory. MaxCount: {MaxCount}", EventName = "BlockedPeersTooManyToLoad")]
    public static partial void BlockedPeersTooManyToLoad(this Microsoft.Extensions.Logging.ILogger logger, int maxCount);

    [LoggerMessage(LogLevel.Information, "All languages loaded. Count: {Count}", EventName = "LanguagesLoaded")]
    public static partial void LanguagesLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Information, "All language texts loaded. Count: {Count}, Elapsed: {TimeSpan}", EventName = "LanguageTextsLoaded")]
    public static partial void LanguageTextsLoaded(this Microsoft.Extensions.Logging.ILogger logger, int count, TimeSpan timeSpan);

    [LoggerMessage(LogLevel.Information, "Language text updated. LanguageCode: {Code}, Platform: {Platform}, Key: {Key}", EventName = "LanguageTextUpdated")]
    public static partial void LanguageTextUpdated(this Microsoft.Extensions.Logging.ILogger logger, string? code, string? platform, string? key);

    [LoggerMessage(LogLevel.Information, "Language text deleted. LanguageCode: {Code}, Platform: {Platform}, Key: {Key}", EventName = "LanguageTextDeleted")]
    public static partial void LanguageTextDeleted(this Microsoft.Extensions.Logging.ILogger logger, string? code, string? platform, string? key);

    [LoggerMessage(LogLevel.Warning, "Batch JSON translation returned invalid JSON, falling back to per-item translation", EventName = "BatchTranslationInvalidJson")]
    public static partial void BatchTranslationInvalidJson(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Warning, "Invalid conference broadcast block. GroupCallId: {GroupCallId}, UserId: {UserId}, ConstructorId: {ConstructorId:x8}", EventName = "InvalidConferenceBroadcastBlock")]
    public static partial void InvalidConferenceBroadcastBlock(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, uint constructorId);

    [LoggerMessage(LogLevel.Debug, "Conference broadcast block accepted. GroupCallId: {GroupCallId}, UserId: {UserId}, Size: {Size}", EventName = "ConferenceBroadcastBlockAccepted")]
    public static partial void ConferenceBroadcastBlockAccepted(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, int size);

    [LoggerMessage(LogLevel.Warning, "Invalid conference block constructor. GroupCallId: {GroupCallId}, UserId: {UserId}", EventName = "InvalidConferenceBlockConstructor")]
    public static partial void InvalidConferenceBlockConstructor(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId);

    [LoggerMessage(LogLevel.Warning, "Failed to deserialize the conference block. GroupCallId: {GroupCallId}, UserId: {UserId}", EventName = "ConferenceBlockDeserializationFailed")]
    public static partial void ConferenceBlockDeserializationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long groupCallId, long userId);

    [LoggerMessage(LogLevel.Information, "Conference block rejected. GroupCallId: {GroupCallId}, UserId: {UserId}, Height: {Height}, JoinedUserId: {JoinedUserId}, RemovedUserIds: {@RemovedUserIds}, OnlyLeft: {OnlyLeft}, Error: {Error}", EventName = "ConferenceBlockRejected")]
    public static partial void ConferenceBlockRejected(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, int height, long joinedUserId, List<long>? removedUserIds, bool onlyLeft, string? error);

    [LoggerMessage(LogLevel.Information, "Conference block applied. GroupCallId: {GroupCallId}, UserId: {UserId}, Height: {Height}, JoinedUserId: {JoinedUserId}, RemovedUserIds: {@RemovedUserIds}, OnlyLeft: {OnlyLeft}", EventName = "ConferenceBlockApplied")]
    public static partial void ConferenceBlockApplied(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, int height, long joinedUserId, List<long>? removedUserIds, bool onlyLeft);

    [LoggerMessage(LogLevel.Information, "Conference participant marked as left. GroupCallId: {GroupCallId}, UserId: {UserId}", EventName = "ConferenceParticipantMarkedAsLeft")]
    public static partial void ConferenceParticipantMarkedAsLeft(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId);

    [LoggerMessage(LogLevel.Warning, "Invalid bot response, an edit requires a message id. BotUserId: {BotUserId}, ChatId: {ChatId}", EventName = "BotResponseInvalid")]
    public static partial void BotResponseInvalid(this Microsoft.Extensions.Logging.ILogger logger, long botUserId, long chatId);

    [LoggerMessage(LogLevel.Warning, "Bot sent too many messages to another bot, the message is not delivered. SenderBotUserId: {SenderBotUserId}, BotUserId: {BotUserId}, ChannelId: {ChannelId}", EventName = "BotToBotMessageLimitExceeded")]
    public static partial void BotToBotMessageLimitExceeded(this Microsoft.Extensions.Logging.ILogger logger, long senderBotUserId, long botUserId, long channelId);

    [LoggerMessage(LogLevel.Information, "The channel views count filter has been rotated. Index: {Index}", EventName = "ChannelViewsFilterRotated")]
    public static partial void ChannelViewsFilterRotated(this Microsoft.Extensions.Logging.ILogger logger, int index);

    [LoggerMessage(LogLevel.Error, "Failed to save the channel views filter", EventName = "ChannelViewsFilterSaveFailed")]
    public static partial void ChannelViewsFilterSaveFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Failed to increment the message views. ChannelId: {ChannelId}, MessageId: {MessageId}", EventName = "ChannelMessageViewsIncrementFailed")]
    public static partial void ChannelMessageViewsIncrementFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long channelId, int messageId);

    [LoggerMessage(LogLevel.Warning, "Channel message views filter is full, new views are not counted until the next rotation. Index: {Index}", EventName = "ChannelMessageViewsFilterIsFull")]
    public static partial void ChannelMessageViewsFilterIsFull(this Microsoft.Extensions.Logging.ILogger logger, int index);

    [LoggerMessage(LogLevel.Warning, "Channel message views filter state is invalid and will be ignored", EventName = "ChannelMessageViewsFilterStateIsInvalid")]
    public static partial void ChannelMessageViewsFilterStateIsInvalid(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Error, "Failed to load the channel views filter state", EventName = "ChannelViewsFilterStateLoadFailed")]
    public static partial void ChannelViewsFilterStateLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "Channel message views filter loaded. Index: {Index}, Bytes: {Length}", EventName = "ChannelMessageViewsFilterLoaded")]
    public static partial void ChannelMessageViewsFilterLoaded(this Microsoft.Extensions.Logging.ILogger logger, int index, int length);

    [LoggerMessage(LogLevel.Warning, "Failed to load the channel message views filter data, the filter configuration may have changed. Index: {Index}", EventName = "ChannelMessageViewsFilterDataLoadFailed")]
    public static partial void ChannelMessageViewsFilterDataLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, int index);

    [LoggerMessage(LogLevel.Error, "Failed to load the channel views filter data", EventName = "ChannelViewsFilterDataLoadFailed")]
    public static partial void ChannelViewsFilterDataLoadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Debug, "Generating the connection JSON. UserId: {UserId}, CallId: {CallId}, Ssrc: {Ssrc}", EventName = "MediasoupConnectionJsonGenerating")]
    public static partial void MediasoupConnectionJsonGenerating(this Microsoft.Extensions.Logging.ILogger logger, long userId, string? callId, int ssrc);

    [LoggerMessage(LogLevel.Debug, "Mediasoup transport created. TransportId: {TransportId}, UserId: {UserId}", EventName = "MediasoupTransportCreatedForConnection")]
    public static partial void MediasoupTransportCreatedForConnection(this Microsoft.Extensions.Logging.ILogger logger, string? transportId, long userId);

    [LoggerMessage(LogLevel.Debug, "Mediasoup transport connected with the client DTLS parameters. TransportId: {TransportId}", EventName = "MediasoupTransportConnectedWithClientDtls")]
    public static partial void MediasoupTransportConnectedWithClientDtls(this Microsoft.Extensions.Logging.ILogger logger, string? transportId);

    [LoggerMessage(LogLevel.Error, "Failed to connect the Mediasoup transport with the client parameters. TransportId: {TransportId}, UserId: {UserId}", EventName = "MediasoupTransportClientDtlsConnectFailed")]
    public static partial void MediasoupTransportClientDtlsConnectFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? transportId, long userId);

    [LoggerMessage(LogLevel.Trace, "Connection JSON generated with the Mediasoup transport. Json: {Json}", EventName = "MediasoupConnectionJsonGenerated")]
    public static partial void MediasoupConnectionJsonGenerated(this Microsoft.Extensions.Logging.ILogger logger, string? json);

    [LoggerMessage(LogLevel.Error, "Failed to create the Mediasoup transport, falling back to the static configuration. UserId: {UserId}, CallId: {CallId}", EventName = "MediasoupTransportCreationFailedUsingFallback")]
    public static partial void MediasoupTransportCreationFailedUsingFallback(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, string? callId);

    [LoggerMessage(LogLevel.Debug, "DTLS fingerprint retrieved from Mediasoup. Fingerprint: {Fingerprint}", EventName = "MediasoupDtlsFingerprintRetrieved")]
    public static partial void MediasoupDtlsFingerprintRetrieved(this Microsoft.Extensions.Logging.ILogger logger, string? fingerprint);

    [LoggerMessage(LogLevel.Error, "Failed to get the DTLS fingerprint from Mediasoup, using the fallback", EventName = "MediasoupDtlsFingerprintRetrievalFailed")]
    public static partial void MediasoupDtlsFingerprintRetrievalFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Debug, "Creating the Mediasoup transport. UserId: {UserId}, CallId: {CallId}, Direction: {Direction}", EventName = "MediasoupTransportCreating")]
    public static partial void MediasoupTransportCreating(this Microsoft.Extensions.Logging.ILogger logger, long userId, string? callId, string? direction);

    [LoggerMessage(LogLevel.Debug, "Mediasoup transport created. TransportId: {TransportId}, UserId: {UserId}", EventName = "MediasoupTransportCreated")]
    public static partial void MediasoupTransportCreated(this Microsoft.Extensions.Logging.ILogger logger, string? transportId, long userId);

    [LoggerMessage(LogLevel.Error, "Failed to create the Mediasoup transport. UserId: {UserId}, CallId: {CallId}", EventName = "MediasoupTransportCreationFailed")]
    public static partial void MediasoupTransportCreationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, string? callId);

    [LoggerMessage(LogLevel.Debug, "Connecting the Mediasoup transport. TransportId: {TransportId}", EventName = "MediasoupTransportConnecting")]
    public static partial void MediasoupTransportConnecting(this Microsoft.Extensions.Logging.ILogger logger, string? transportId);

    [LoggerMessage(LogLevel.Debug, "Mediasoup transport connected. TransportId: {TransportId}", EventName = "MediasoupTransportConnected")]
    public static partial void MediasoupTransportConnected(this Microsoft.Extensions.Logging.ILogger logger, string? transportId);

    [LoggerMessage(LogLevel.Error, "Failed to connect the Mediasoup transport. TransportId: {TransportId}", EventName = "MediasoupTransportConnectFailed")]
    public static partial void MediasoupTransportConnectFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? transportId);

    [LoggerMessage(LogLevel.Debug, "Creating the Mediasoup producer. TransportId: {TransportId}, Kind: {Kind}", EventName = "MediasoupProducerCreating")]
    public static partial void MediasoupProducerCreating(this Microsoft.Extensions.Logging.ILogger logger, string? transportId, string? kind);

    [LoggerMessage(LogLevel.Debug, "Mediasoup producer created. ProducerId: {ProducerId}, TransportId: {TransportId}", EventName = "MediasoupProducerCreated")]
    public static partial void MediasoupProducerCreated(this Microsoft.Extensions.Logging.ILogger logger, string? producerId, string? transportId);

    [LoggerMessage(LogLevel.Error, "Failed to create the Mediasoup producer. TransportId: {TransportId}", EventName = "MediasoupProducerCreationFailed")]
    public static partial void MediasoupProducerCreationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? transportId);

    [LoggerMessage(LogLevel.Debug, "Creating the Mediasoup consumer. TransportId: {TransportId}, ProducerId: {ProducerId}", EventName = "MediasoupConsumerCreating")]
    public static partial void MediasoupConsumerCreating(this Microsoft.Extensions.Logging.ILogger logger, string? transportId, string? producerId);

    [LoggerMessage(LogLevel.Debug, "Mediasoup consumer created. ConsumerId: {ConsumerId}, TransportId: {TransportId}", EventName = "MediasoupConsumerCreated")]
    public static partial void MediasoupConsumerCreated(this Microsoft.Extensions.Logging.ILogger logger, string? consumerId, string? transportId);

    [LoggerMessage(LogLevel.Error, "Failed to create the Mediasoup consumer. TransportId: {TransportId}", EventName = "MediasoupConsumerCreationFailed")]
    public static partial void MediasoupConsumerCreationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? transportId);

    [LoggerMessage(LogLevel.Information, "Conference does not exist, recreating it. MeetingId: {MeetingId}", EventName = "ConferenceNotFoundRecreating")]
    public static partial void ConferenceNotFoundRecreating(this Microsoft.Extensions.Logging.ILogger logger, string? meetingId);

    [LoggerMessage(LogLevel.Warning, "Message encryption master key does not exist. KeyId: {KeyId}", EventName = "MessageEncryptionMasterKeyNotFound")]
    public static partial void MessageEncryptionMasterKeyNotFound(this Microsoft.Extensions.Logging.ILogger logger, int keyId);

    [LoggerMessage(LogLevel.Information, "Giveaway winners selected. GiveawayId: {GiveawayId}, CandidateCount: {CandidateCount}, WinnerCount: {WinnerCount}", EventName = "GiveawayWinnersSelected")]
    public static partial void GiveawayWinnersSelected(this Microsoft.Extensions.Logging.ILogger logger, long giveawayId, long candidateCount, int winnerCount);

    [LoggerMessage(LogLevel.Warning, "Invalid group call parameters. GroupCallId: {GroupCallId}, UserId: {UserId}", EventName = "InvalidGroupCallParams")]
    public static partial void InvalidGroupCallParams(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long groupCallId, long userId);

    [LoggerMessage(LogLevel.Information, "User joined the group call. GroupCallId: {GroupCallId}, UserId: {UserId}, Endpoint: {Endpoint}", EventName = "UserJoinedGroupCall")]
    public static partial void UserJoinedGroupCall(this Microsoft.Extensions.Logging.ILogger logger, long groupCallId, long userId, string? endpoint);

    [LoggerMessage(LogLevel.Warning, "Failed to leave the media server. GroupCallId: {GroupCallId}, UserId: {UserId}, Endpoint: {Endpoint}", EventName = "LeaveMediaServerFailed")]
    public static partial void LeaveMediaServerFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long groupCallId, long userId, string? endpoint);

    [LoggerMessage(LogLevel.Information, "Contacts imported. UserId: {UserId}, ElapsedMs: {ElapsedMilliseconds}", EventName = "ContactsImported")]
    public static partial void ContactsImported(this Microsoft.Extensions.Logging.ILogger logger, long userId, long elapsedMilliseconds);

    [LoggerMessage(LogLevel.Information, "Login restriction entities refreshed. Count: {Count}", EventName = "LoginRestrictionEntitiesRefreshed")]
    public static partial void LoginRestrictionEntitiesRefreshed(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Error, "FileServer gRPC call failed with a transient status. StatusCode: {StatusCode}", EventName = "FileServerGrpcTransientFailure")]
    public static partial void FileServerGrpcTransientFailure(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, global::Grpc.Core.StatusCode statusCode);

    [LoggerMessage(LogLevel.Error, "Failed to save the media", EventName = "SaveMediaFailed")]
    public static partial void SaveMediaFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "The scheduled message can not be sent any more and is deleted. ScheduledId: {ScheduledId}, Error: {Error}", EventName = "ScheduledMessageDeleted")]
    public static partial void ScheduledMessageDeleted(this Microsoft.Extensions.Logging.ILogger logger, string? scheduledId, string? error);

    [LoggerMessage(LogLevel.Information, "Skipping the scheduled message. ScheduledId: {ScheduledId}, Reason: {Message}", EventName = "ScheduledMessageSkipped")]
    public static partial void ScheduledMessageSkipped(this Microsoft.Extensions.Logging.ILogger logger, string? scheduledId, string? message);

    [LoggerMessage(LogLevel.Information, "Legacy id counter found, idType={IdType} key={Key} legacyMax={LegacyMax}", EventName = "LegacyIdCounterFound")]
    public static partial void LegacyIdCounterFound(this Microsoft.Extensions.Logging.ILogger logger, IdType idType, long key, long legacyMax);

    [LoggerMessage(LogLevel.Error, "Failed to take back the stars of paid messages. PayeePeerId: {PayeePeerId}, SenderUserId: {SenderUserId}, Stars: {Stars}", EventName = "PaidMessageStarsTakeBackFailed")]
    public static partial void PaidMessageStarsTakeBackFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long payeePeerId, long senderUserId, long stars);

    [LoggerMessage(LogLevel.Information, "Invalid SRP A value received. UserId: {UserId}", EventName = "InvalidSrpAReceived")]
    public static partial void InvalidSrpAReceived(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Warning, "Unknown password update operation. UserId: {UserId}", EventName = "UnknownPasswordUpdateOperation")]
    public static partial void UnknownPasswordUpdateOperation(this Microsoft.Extensions.Logging.ILogger logger, long userId);

    [LoggerMessage(LogLevel.Error, "Phone call state cache operation failed. Operation: {Operation}", EventName = "PhoneCallStateCacheOperationFailed")]
    public static partial void PhoneCallStateCacheOperationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string operation);

    [LoggerMessage(LogLevel.Information, "No auto reply messages found, skip sending. ToPeer: {ToPeer}, ShortcutId: {ShortcutId}", EventName = "NoAutoReplyMessagesFound")]
    public static partial void NoAutoReplyMessagesFound(this Microsoft.Extensions.Logging.ILogger logger, Peer? toPeer, int shortcutId);

    [LoggerMessage(LogLevel.Warning, "Get sent random id failed, userId={UserId}, randomId={RandomId}", EventName = "GetSentRandomIdFailed")]
    public static partial void GetSentRandomIdFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, long randomId);

    [LoggerMessage(LogLevel.Warning, "Reserve pending random id failed, userId={UserId}, randomId={RandomId}", EventName = "ReservePendingRandomIdFailed")]
    public static partial void ReservePendingRandomIdFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, long randomId);

    [LoggerMessage(LogLevel.Warning, "Save sent random id failed, userId={UserId}, randomId={RandomId}", EventName = "SaveSentRandomIdFailed")]
    public static partial void SaveSentRandomIdFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, long randomId);

    [LoggerMessage(LogLevel.Warning, "Release pending random id failed, userId={UserId}, randomId={RandomId}", EventName = "ReleasePendingRandomIdFailed")]
    public static partial void ReleasePendingRandomIdFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId, long randomId);

    [LoggerMessage(LogLevel.Warning, "Save slow mode last send date failed, channelId={ChannelId}, userId={UserId}", EventName = "SaveSlowModeLastSendDateFailed")]
    public static partial void SaveSlowModeLastSendDateFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long channelId, long userId);

    [LoggerMessage(LogLevel.Warning, "Remove slow mode last send date failed, channelId={ChannelId}, userId={UserId}", EventName = "RemoveSlowModeLastSendDateFailed")]
    public static partial void RemoveSlowModeLastSendDateFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long channelId, long userId);

    [LoggerMessage(LogLevel.Warning, "Get slow mode last send date failed, channelId={ChannelId}, userId={UserId}", EventName = "GetSlowModeLastSendDateFailed")]
    public static partial void GetSlowModeLastSendDateFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long channelId, long userId);

    [LoggerMessage(LogLevel.Information, "Star gift documents loaded. GiftCount: {GiftCount}, Count: {Count}, TotalCount: {TotalCount}, Elapsed: {Time}", EventName = "StarGiftDocumentsLoaded")]
    public static partial void StarGiftDocumentsLoaded(this Microsoft.Extensions.Logging.ILogger logger, int giftCount, int count, int totalCount, TimeSpan time);

   
    [LoggerMessage(LogLevel.Information, "Sticker ids added to the cache. Count: {Count}", EventName = "StickerIdsCached")]
    public static partial void StickerIdsCached(this Microsoft.Extensions.Logging.ILogger logger, int count);

    [LoggerMessage(LogLevel.Warning, "Failed to move the sticker set to the top. UserId: {UserId}", EventName = "MoveStickerSetToTopFailed")]
    public static partial void MoveStickerSetToTopFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Warning, "LibreTranslate API request failed", EventName = "LibreTranslateRequestFailed")]
    public static partial void LibreTranslateRequestFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Warning, "getDifference: the client pts is ahead of the server. UserId: {UserId}, Pts: {Pts}, Horizon: {Horizon}", EventName = "ClientPtsAheadOfServer")]
    public static partial void ClientPtsAheadOfServer(this Microsoft.Extensions.Logging.ILogger logger, long userId, int pts, int horizon);

    [LoggerMessage(LogLevel.Warning, "getDifference: updates after the client pts are not available and the client does not support differenceTooLong. UserId: {UserId}, Pts: {Pts}, Horizon: {Horizon}", EventName = "DifferenceTooLongNotSupported")]
    public static partial void DifferenceTooLongNotSupported(this Microsoft.Extensions.Logging.ILogger logger, long userId, int pts, int horizon);

    [LoggerMessage(LogLevel.Warning, "Update log entry below the floor is dropped, box={Box} pts={Pts} ptsCount={PtsCount} floorPts={FloorPts}", EventName = "UpdateLogEntryBelowTheFloorIs")]
    public static partial void UpdateLogEntryBelowTheFloorIs(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts, int ptsCount, int floorPts);

    [LoggerMessage(LogLevel.Debug, "Update log entry already exists, box={Box} pts={Pts}", EventName = "UpdateLogEntryAlreadyExists")]
    public static partial void UpdateLogEntryAlreadyExists(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts);

    [LoggerMessage(LogLevel.Warning, "Update log entry fell below the floor during insert and was removed, box={Box} pts={Pts} floorPts={FloorPts}", EventName = "UpdateLogEntryFellBelowTheFloor")]
    public static partial void UpdateLogEntryFellBelowTheFloor(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts, int floorPts);

    [LoggerMessage(LogLevel.Debug, "Update log snapshots redacted, box={Box} entries={Count}", EventName = "UpdateLogSnapshotsRedacted")]
    public static partial void UpdateLogSnapshotsRedacted(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, long count);

    [LoggerMessage(LogLevel.Debug, "Update log qts entries redacted, box={Box} authKeyId={AuthKeyId} maxQts={MaxQts} entries={Count}", EventName = "UpdateLogQtsEntriesRedacted")]
    public static partial void UpdateLogQtsEntriesRedacted(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, long authKeyId, int maxQts, long count);

    [LoggerMessage(LogLevel.Warning, "Update box does not exist, it is created from the first entry, box={Box} floorPts={FloorPts}", EventName = "UpdateBoxDoesNotExist")]
    public static partial void UpdateBoxDoesNotExist(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int floorPts);

    [LoggerMessage(LogLevel.Warning, "Update log hole voided, box={Box} pts=[{Start},{End}]", EventName = "UpdateLogHoleVoided")]
    public static partial void UpdateLogHoleVoided(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int start, int end);

    [LoggerMessage(LogLevel.Debug, "Update log trimmed, box={Box} floorPts={FloorPts} entries={Count}", EventName = "UpdateLogTrimmed")]
    public static partial void UpdateLogTrimmed(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int floorPts, long count);

    [LoggerMessage(LogLevel.Warning, "Update log entry arrived after its pts was voided, it needs new pts, box={Box} pts={Pts} ptsCount={PtsCount} sourceId={SourceId}", EventName = "UpdateLogEntryArrivedAfterItsPts")]
    public static partial void UpdateLogEntryArrivedAfterItsPts(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts, int ptsCount, string? sourceId);

    [LoggerMessage(LogLevel.Error, "Update log pts is used by another entry, box={Box} pts={Pts} sourceId={SourceId} existingPts={ExistingPts} existingSourceId={ExistingSourceId}", EventName = "UpdateLogPtsIsUsedByAnother")]
    public static partial void UpdateLogPtsIsUsedByAnother(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts, string? sourceId, int existingPts, string? existingSourceId);

    [LoggerMessage(LogLevel.Warning, "Update log seq is unavailable, box={Box} seq={Seq} sourceId={SourceId}", EventName = "UpdateLogSeqIsUnavailable")]
    public static partial void UpdateLogSeqIsUnavailable(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int seq, string? sourceId);

    [LoggerMessage(LogLevel.Error, "Update log seq entry could not be written, box={Box} sourceId={SourceId}", EventName = "UpdateLogSeqEntryCouldNotBe")]
    public static partial void UpdateLogSeqEntryCouldNotBe(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, string? sourceId);

    [LoggerMessage(LogLevel.Warning, "Update log entry pts are not contiguous, box={Box} pts=[{PtsStart},{Pts}] consumedPtsCount={ConsumedPtsCount}", EventName = "UpdateLogEntryPtsAreNotContiguous")]
    public static partial void UpdateLogEntryPtsAreNotContiguous(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int ptsStart, int pts, int consumedPtsCount);

    [LoggerMessage(LogLevel.Warning, "Update log entry gets new pts, box={Box} pts={Pts} newPts={NewPts} sourceId={SourceId}", EventName = "UpdateLogEntryGetsNewPts")]
    public static partial void UpdateLogEntryGetsNewPts(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts, int newPts, string? sourceId);

    [LoggerMessage(LogLevel.Error, "Update log entry could not be written, box={Box} pts={Pts} sourceId={SourceId}", EventName = "UpdateLogEntryCouldNotBeWritten")]
    public static partial void UpdateLogEntryCouldNotBeWritten(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int pts, string? sourceId);

    [LoggerMessage(LogLevel.Information, "Queue processor started. DataType: {TypeName}", EventName = "ProcessorStarted")]
    public static partial void ProcessorStarted(this Microsoft.Extensions.Logging.ILogger logger, string? typeName);

    [LoggerMessage(LogLevel.Information, "Paid message stars are given back. SenderUserId: {SenderUserId}, ToPeerId: {ToPeerId}, Stars: {Stars}, MessageCount: {MessageCount}, ReqMsgId: {ReqMsgId}", EventName = "PaidMessagePaymentReverted")]
    public static partial void PaidMessagePaymentReverted(this Microsoft.Extensions.Logging.ILogger logger, long senderUserId, long toPeerId, long stars, int messageCount, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Failed to transfer the star gift of the accepted offer, the escrowed stars are refunded. UserId: {UserId}, TransactionId: {TransactionId}, Error: {Error}", EventName = "StarGiftOfferEscrowRefunded")]
    public static partial void StarGiftOfferEscrowRefunded(this Microsoft.Extensions.Logging.ILogger logger, long userId, string transactionId, string error);

    [LoggerMessage(LogLevel.Warning, "Failed to decrypt the message. OwnerPeerId: {OwnerPeerId}, MessageId: {MessageId}", EventName = "MessageDecryptionFailed")]
    public static partial void MessageDecryptionFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long ownerPeerId, int messageId);

    [LoggerMessage(LogLevel.Warning, "Failed to create the conference endpoint. StatusCode: {StatusCode}, Response: {Response}", EventName = "ConferenceEndpointCreationFailed")]
    public static partial void ConferenceEndpointCreationFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, global::System.Net.HttpStatusCode statusCode, string response);

    [LoggerMessage(LogLevel.Trace, "Media server data: {Data}", EventName = "MediaServerTrace")]
    public static partial void MediaServerTrace(this Microsoft.Extensions.Logging.ILogger logger, string? data);

    [LoggerMessage(LogLevel.Warning, "Livekit: failed to remove the signalling participant. Identity: {Identity}, MeetingId: {MeetingId}", EventName = "LivekitSignallingParticipantRemoveFailed")]
    public static partial void LivekitSignallingParticipantRemoveFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? identity, string? meetingId);

    [LoggerMessage(LogLevel.Warning, "Distributed user status cache read failed, falling back to an empty status. UserId: {UserId}", EventName = "UserStatusCacheReadFailed")]
    public static partial void UserStatusCacheReadFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Warning, "Distributed user status cache write failed. UserId: {UserId}", EventName = "UserStatusCacheWriteFailed")]
    public static partial void UserStatusCacheWriteFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, long userId);

    [LoggerMessage(LogLevel.Warning, "Orphaned pre-restart update log hole voided, box={Box} pts=[{Start},{End}]", EventName = "OrphanedUpdateLogHoleVoided")]
    public static partial void OrphanedUpdateLogHoleVoided(this Microsoft.Extensions.Logging.ILogger logger, UpdateBoxKey box, int start, int end);

    [LoggerMessage(LogLevel.Debug, "Subscriber failure recorded, the domain event stays in the update outbox. SubscriberType: {SubscriberType}, EventType: {EventType}, EventId: {EventId}, ExceptionSwallowed: {ExceptionSwallowed}", EventName = "UpdateLogSubscriberFailureRecorded")]
    public static partial void UpdateLogSubscriberFailureRecorded(this Microsoft.Extensions.Logging.ILogger logger, string subscriberType, string eventType, string? eventId, bool exceptionSwallowed);

    [LoggerMessage(LogLevel.Debug, "Dispatch failure recorded, the domain event stays in the update outbox. EventType: {EventType}, EventId: {EventId}", EventName = "UpdateLogDispatchFailureRecorded")]
    public static partial void UpdateLogDispatchFailureRecorded(this Microsoft.Extensions.Logging.ILogger logger, string eventType, string? eventId);
}
