using EventFlow.Sagas;
using MyTelegram.Domain.Sagas;
using MyTelegram.EventFlow;

namespace MyTelegram.Messenger.NativeAot;

public class MySagaAggregateStore(
    IAggregateStore aggregateStore,
    ILogger<MySagaAggregateStore> logger,
    ICommandBus commandBus,
    IUpdateLogService? updateLogService = null,
    IDurableSagaStore? durableSagaStore = null,
    IOptions<DurableSagaOptions>? durableSagaOptions = null,
    TimeProvider? timeProvider = null)
    : SagaStore, ITransientDependency
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public override async Task<ISaga> UpdateAsync(ISagaId sagaId,
        Type sagaType,
        ISourceId sourceId,
        Func<ISaga, CancellationToken, Task> updateSaga,
        CancellationToken cancellationToken)
    {
        ISaga? saga = null;
        // The update is retried after an optimistic concurrency conflict, the pts allocated by a discarded attempt
        // are given to the next attempt; any allocations not reused by the committed attempt are voided immediately.
        var committed = false;
        using (var allocationScope = IdAllocationScope.Begin())
        {
            try
            {
                await UpdateInternalAsync(sagaId,
                    sagaType,
                    sourceId,
                    async (s,
                        c) =>
                    {
                        allocationScope.BeginAttempt();
                        await updateSaga(s, c);
                        saga = s;
                    }, cancellationToken);
                committed = true;
            }
            finally
            {
                await VoidUnusedAllocationsAsync(allocationScope, committed);
            }
        }
        if (saga == null)
        {
            return saga!;
        }

        var isDurable = saga is IDurableSaga && durableSagaStore != null;
        if (isDurable)
        {
            var pendingCommandTypes = saga is IPeekableSaga peekable
                ? peekable.PeekPendingCommandTypes()
                : [];
            var version = saga is IAggregateRoot aggregateRoot ? aggregateRoot.Version : 0;
            var nowMs = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
            try
            {
                await durableSagaStore!.UpsertInFlightAsync(new DurableSagaRecord(
                    sagaId.Value,
                    sagaType.FullName ?? sagaType.Name,
                    DurableSagaStatus.InFlight,
                    version,
                    pendingCommandTypes,
                    nowMs,
                    nowMs), CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.SagaInFlightCheckpointPersistFailed(ex, sagaType.Name, sagaId.Value);
            }
        }

        try
        {
            await saga.PublishAsync(commandBus, cancellationToken);
        }
        catch (Exception ex)
        {
            if (isDurable)
            {
                try
                {
                    await durableSagaStore!.MarkPublishFailedAsync(
                        sagaId.Value,
                        ex.Message,
                        _timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
                        CancellationToken.None);
                }
                catch (Exception storeEx)
                {
                    logger.SagaPublishFailureRecordFailed(storeEx, sagaType.Name, sagaId.Value);
                }
            }

            throw;
        }

        if (isDurable)
        {
            var now = _timeProvider.GetUtcNow();
            var nowMs = now.ToUnixTimeMilliseconds();
            try
            {
                if (saga.State == SagaState.Completed)
                {
                    var retention = durableSagaOptions?.Value.CompletedRetention ?? TimeSpan.FromHours(1);
                    await durableSagaStore!.MarkCompletedAsync(
                        sagaId.Value,
                        nowMs,
                        now.UtcDateTime.Add(retention),
                        CancellationToken.None);
                }
                else
                {
                    var version = saga is IAggregateRoot aggregateRoot ? aggregateRoot.Version : 0;
                    await durableSagaStore!.UpsertInFlightAsync(new DurableSagaRecord(
                        sagaId.Value,
                        sagaType.FullName ?? sagaType.Name,
                        DurableSagaStatus.InFlight,
                        version,
                        [],
                        nowMs,
                        nowMs), CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                logger.SagaPostPublishCheckpointUpdateFailed(ex, sagaType.Name, sagaId.Value);
            }
        }

        return saga;
    }

    private async Task VoidUnusedAllocationsAsync(IdAllocationScope scope, bool committed)
    {
        if (updateLogService == null)
        {
            return;
        }

        var unused = scope.GetUnusedAllocations(committed);
        foreach (var allocation in unused)
        {
            if (allocation.IdType is not (IdType.Pts or IdType.Qts) || allocation.Value <= 0 || allocation.Count <= 0)
            {
                continue;
            }

            var box = allocation.IdType == IdType.Qts
                ? UpdateBoxKey.ForQts(allocation.Key)
                : UpdateBoxKey.ForPts(allocation.Key);
            try
            {
                await updateLogService.VoidAsync(box, (int)allocation.Value, allocation.Count, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.VoidUnusedAllocationFailed(ex, box, allocation.Value, allocation.Count);
            }
        }
    }

    private async Task<IReadOnlyCollection<IDomainEvent>> UpdateInternalAsync(ISagaId sagaId,
        Type sagaType,
        ISourceId sourceId,
        Func<ISaga, CancellationToken, Task> updateSaga,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<IDomainEvent> domainEvents;
        switch (sagaId)
        {
            case PinForwardedChannelMessageSagaId pinForwardedChannelMessageSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<PinForwardedChannelMessageSaga, PinForwardedChannelMessageSagaId>(
                        pinForwardedChannelMessageSagaId, sourceId, updateSaga, cancellationToken);
                break;
           
           
            case LeaveChannelSagaId leaveChannelSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<LeaveChannelSaga, LeaveChannelSagaId>(leaveChannelSagaId, sourceId,
                        updateSaga, cancellationToken);
                break;
           
            case SetDiscussionGroupSagaId setDiscussionGroupSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<SetDiscussionGroupSaga, SetDiscussionGroupSagaId>(
                        setDiscussionGroupSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case UnpinAllMessagesSagaId unPinAllMessagesSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<UnpinAllMessagesSaga, UnpinAllMessagesSagaId>(
                        unPinAllMessagesSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case UpdateMessagePinnedSagaId updateMessagePinnedSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId>(
                        updateMessagePinnedSagaId, sourceId, updateSaga, cancellationToken);
                break;
            
            case DeleteChannelMessagesSagaId deleteChannelMessagesSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>(
                        deleteChannelMessagesSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case DeleteMessagesSaga4Id deleteMessagesSaga4Id:
                domainEvents =
                    await aggregateStore.UpdateAsync<DeleteMessagesSaga4, DeleteMessagesSaga4Id>(deleteMessagesSaga4Id,
                        sourceId, updateSaga, cancellationToken);
                break;
            case DeleteReplyMessagesSagaId deleteReplyMessagesSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId>(
                        deleteReplyMessagesSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case EditExportedChatInviteSagaId editExportedChatInviteSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<EditExportedChatInviteSaga, EditExportedChatInviteSagaId>(
                        editExportedChatInviteSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case ImportChatInviteSagaId importChatInviteSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<ImportChatInviteSaga, ImportChatInviteSagaId>(
                        importChatInviteSagaId, sourceId, updateSaga, cancellationToken);
                break;
           
            case EditPeerFoldersSagaId editPeerFoldersSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<EditPeerFoldersSaga, EditPeerFoldersSagaId>(editPeerFoldersSagaId,
                        sourceId, updateSaga, cancellationToken);
                break;
            //case DeleteMessageSaga2Id deleteMessageSaga2Id:
            //    domainEvents = await _aggregateStore
            //        .UpdateAsync<DeleteMessageSaga2, DeleteMessageSaga2Id>(deleteMessageSaga2Id,
            //            sourceId,
            //            updateSaga,
            //            cancellationToken);
            //    break;

            case ApproveJoinChannelSagaId approveJoinChannelSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<ApproveJoinChannelSaga, ApproveJoinChannelSagaId>(
                        approveJoinChannelSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case ClearHistorySagaId clearHistorySagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<ClearHistorySaga, ClearHistorySagaId>(clearHistorySagaId, sourceId,
                        updateSaga, cancellationToken);
                break;
            case CreateChannelSagaId createChannelSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<CreateChannelSaga, CreateChannelSagaId>(createChannelSagaId,
                        sourceId, updateSaga, cancellationToken);
                break;

            case CreateUserSagaId createUserSagaId:
                domainEvents = await aggregateStore.UpdateAsync<CreateUserSaga, CreateUserSagaId>(
                    createUserSagaId, sourceId, updateSaga, cancellationToken);
                break;
           
            case EditAdminSagaId editAdminSagaId:
                domainEvents = await aggregateStore.UpdateAsync<EditAdminSaga, EditAdminSagaId>(
                    editAdminSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case EditBannedSagaId editBannedSagaId:
                domainEvents = await aggregateStore.UpdateAsync<EditBannedSaga, EditBannedSagaId>(
                    editBannedSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case EditChannelPhotoSagaId editChannelPhotoSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<EditChannelPhotoSaga, EditChannelPhotoSagaId>(
                        editChannelPhotoSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case EditChannelTitleSagaId editChannelTitleSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<EditChannelTitleSaga, EditChannelTitleSagaId>(
                        editChannelTitleSagaId, sourceId, updateSaga, cancellationToken);
                break;

            case EditMessageSagaId editMessageSagaId:
                domainEvents = await aggregateStore.UpdateAsync<EditMessageSaga, EditMessageSagaId>(
                    editMessageSagaId, sourceId, updateSaga, cancellationToken);
                break;
            case ForwardMessageSagaId forwardMessageSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<ForwardMessageSaga, ForwardMessageSagaId>(forwardMessageSagaId,
                        sourceId, updateSaga, cancellationToken);
                break;
            case ImportContactsSagaId importContactsSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<ImportContactsSaga, ImportContactsSagaId>(importContactsSagaId,
                        sourceId, updateSaga, cancellationToken);
                break;
            case InviteToChannelSagaId inviteToChannelSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<InviteToChannelSaga, InviteToChannelSagaId>(inviteToChannelSagaId,
                        sourceId, updateSaga, cancellationToken);
                break;
            case JoinChannelSagaId joinChannelSagaId:
                domainEvents = await aggregateStore.UpdateAsync<JoinChannelSaga, JoinChannelSagaId>(
                    joinChannelSagaId, sourceId, updateSaga, cancellationToken);
                break;
            //case MessageSagaId messageSagaId:
            //    domainEvents = await _aggregateStore.UpdateAsync<MessageSaga, MessageSagaId>(messageSagaId, sourceId, updateSaga, cancellationToken);
            //    break;

           
            case ReadChannelHistorySagaId readChannelHistorySagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<ReadChannelHistorySaga, ReadChannelHistorySagaId>(
                        readChannelHistorySagaId, sourceId, updateSaga, cancellationToken);
                break;
            case ReadHistorySagaId readHistorySagaId:
                domainEvents = await aggregateStore.UpdateAsync<ReadHistorySaga, ReadHistorySagaId>(
                    readHistorySagaId, sourceId, updateSaga, cancellationToken);
                break;
            //case RecoveryPasswordSagaId recoveryPasswordSagaId:
            //    domainEvents = await aggregateStore.UpdateAsync<RecoveryPasswordSaga, RecoveryPasswordSagaId>(recoveryPasswordSagaId, sourceId, updateSaga, cancellationToken);
            //    break;
           
            case SignInSagaId signInSagaId:
                domainEvents = await aggregateStore.UpdateAsync<SignInSaga, SignInSagaId>(signInSagaId,
                    sourceId, updateSaga, cancellationToken);
                break;
            case UpdateContactProfilePhotoSagaId updateContactProfilePhotoSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<UpdateContactProfilePhotoSaga, UpdateContactProfilePhotoSagaId>(
                        updateContactProfilePhotoSagaId, sourceId, updateSaga, cancellationToken);
                break;
            //case UpdatePinnedMessageSagaId updatePinnedMessageSagaId:
            //    domainEvents =
            //        await aggregateStore.UpdateAsync<UpdatePinnedMessageSaga, UpdatePinnedMessageSagaId>(
            //            updatePinnedMessageSagaId, sourceId, updateSaga, cancellationToken);
            //    break;
            case UpdateUserNameSagaId updateUserNameSagaId:
                domainEvents =
                    await aggregateStore.UpdateAsync<UpdateUserNameSaga, UpdateUserNameSagaId>(updateUserNameSagaId,
                        sourceId, updateSaga, cancellationToken);
                break;
            case UserSignUpSagaId userSignUpSagaId:
                domainEvents = await aggregateStore.UpdateAsync<UserSignUpSaga, UserSignUpSagaId>(
                    userSignUpSagaId, sourceId, updateSaga, cancellationToken);
                break;
           
            case VoteSagaId voteSagaId:
                domainEvents = await aggregateStore.UpdateAsync<VoteSaga, VoteSagaId>(voteSagaId, sourceId,
                    updateSaga, cancellationToken);
                break;
            case SendMessageSagaId sendMessageSagaId:
                domainEvents = await aggregateStore.UpdateAsync<SendMessageSaga, SendMessageSagaId>(
                    sendMessageSagaId, sourceId, updateSaga, cancellationToken);
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    $"Should add {sagaType.Name} to {this.GetType().FullName}.UpdateAsync");
        }

        return domainEvents;
    }
}