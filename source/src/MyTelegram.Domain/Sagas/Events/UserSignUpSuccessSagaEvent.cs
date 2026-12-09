namespace MyTelegram.Domain.Sagas.Events;

public class UserSignUpSuccessSagaEvent(
    RequestInfo requestInfo,
    long userId,
    string phoneNumber,
    string firstName,
    string? lastName
    )
    : RequestAggregateEvent2<UserSignUpSaga, UserSignUpSagaId>(requestInfo)
{
    public string PhoneNumber { get; } = phoneNumber;
    public string FirstName { get; } = firstName;
    public string? LastName { get; } = lastName;
    public long UserId { get; } = userId;
}