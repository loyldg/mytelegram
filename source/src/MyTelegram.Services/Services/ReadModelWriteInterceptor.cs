using EventFlow.ReadStores;
using MyTelegram.EventFlow;
using MyTelegram.EventFlow.ReadStores;

namespace MyTelegram.Services.Services;

public class ReadModelWriteInterceptor : IReadModelWriteInterceptor, ITransientDependency
{
    public void OnUpdate<TReadModel>(IReadModelContext readModelContext, TReadModel readModel, IReadOnlyCollection<IDomainEvent> domainEvents) where TReadModel : IReadModel
    {
        if (readModel is IMyReadModel myReadModel)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            
            if (readModelContext.IsNew)
            {
                myReadModel.CreatedAt = now;
                myReadModel.LastUpdatedAt = now;
            }
            else
            {
                if (readModelContext.IsMarkedForDeletion)
                {
                    myReadModel.IsDeleted = true;
                    myReadModel.DeletedAt = now;
                }
                else
                {
                    myReadModel.LastUpdatedAt = now;
                }
            }

            foreach (var domainEvent in domainEvents)
            {
                var aggregateEvent = domainEvent.GetAggregateEvent();
                if (aggregateEvent is IHasRequestInfo hasRequestInfo)
                {
                    if (readModelContext.IsNew)
                    {
                        myReadModel.CreatedBy = hasRequestInfo.RequestInfo.UserId;
                        myReadModel.LastUpdatedAt = hasRequestInfo.RequestInfo.UserId;
                    }
                    else
                    {
                        if (readModelContext.IsMarkedForDeletion)
                        {
                            myReadModel.DeletedBy = hasRequestInfo.RequestInfo.UserId;
                        }
                        else
                        {
                            myReadModel.LastUpdatedBy = hasRequestInfo.RequestInfo.UserId;
                        }
                    }
                }
            }
        }
    }
}