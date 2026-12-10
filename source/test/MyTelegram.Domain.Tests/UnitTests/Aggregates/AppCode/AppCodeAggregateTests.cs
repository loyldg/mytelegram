namespace MyTelegram.Domain.Tests.UnitTests.Aggregates.AppCode;

public class AppCodeAggregateTests : TestsFor<AppCodeAggregate>
{
    private readonly string _inValidPhoneCodeHash = "2";
    private readonly int _maxFailedCount = 5;
    private readonly string _phoneNumber = "0";
    private readonly string _validPhoneCodeHash = "1";
    public AppCodeAggregateTests()
    {
        Fixture.Customize<AppCodeId>(c => c.FromFactory(() => AppCodeId.Create(_phoneNumber, _validPhoneCodeHash)));
    }

    [Fact]
    public void Cancel_AppCode_Success()
    {
        CreateAppCodeAggregate();

        Sut.CancelCode(A<RequestInfo>(), _phoneNumber, _validPhoneCodeHash);

        Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<AppCodeCanceledEvent>();
    }

    [Fact]
    public void CheckSignInCode_Exceeded_Max_Failed_Count_Throws_Exception()
    {
        CreateAppCodeAggregate();
        var aggregateEvent = new CheckSignInCodeCompletedEvent(A<RequestInfo>(), false, 1);
        var aggregateEvents = Enumerable.Repeat(aggregateEvent, _maxFailedCount + 1);
        var domainEvents = aggregateEvents.Select((p,
                index) => ADomainEvent<AppCodeAggregate, AppCodeId, CheckSignInCodeCompletedEvent>(p, Sut.Version + index + 1))
            .ToList();
        Sut.ApplyEvents(domainEvents);

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignInCode(A<RequestInfo>(), _validPhoneCodeHash, A<long>()));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeInvalid);
    }

    [Fact]
    public void CheckSignInCode_With_Canceled_Code_Throws_Exception()
    {
        CreateAppCodeAggregate();
        var domainEvent = ADomainEvent<AppCodeAggregate, AppCodeId, AppCodeCanceledEvent>(Sut.Version + 1);
        Sut.ApplyEvents(new IDomainEvent[] { domainEvent });

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignInCode(A<RequestInfo>(), _validPhoneCodeHash, A<long>()));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    }

    [Fact]
    public void CheckSignInCode_With_Correct_PhoneCode()
    {
        CreateAppCodeAggregate();

        Sut.CheckSignInCode(A<RequestInfo>(), _validPhoneCodeHash, A<long>());

        Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<CheckSignInCodeCompletedEvent>();
    }

    [Fact]
    public void CheckSignInCode_With_Empty_PhoneCode_Throws_Exception()
    {
        CreateAppCodeAggregate(expireMinutes: -5);

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignInCode(A<RequestInfo>(), string.Empty, A<long>()));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeEmpty);
    }

    [Fact]
    public void CheckSignInCode_With_Expire_PhoneCode_Throws_Exception()
    {
        CreateAppCodeAggregate(expireMinutes: -5);

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignInCode(A<RequestInfo>(), _validPhoneCodeHash, A<long>()));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    }

    [Fact]
    public void CheckSignInCode_With_Invalid_PhoneCode()
    {
        CreateAppCodeAggregate();

        Sut.CheckSignInCode(A<RequestInfo>(), _inValidPhoneCodeHash, A<long>());

        var checkSignUpCodeCompletedEvent = Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<CheckSignInCodeCompletedEvent>();
        checkSignUpCodeCompletedEvent.IsCodeValid.ShouldBeFalse();
    }

    [Fact]
    public void CheckSignUpCode_Exceeded_Max_Failed_Count_Throws_Exception()
    {
        CreateAppCodeAggregate();
        var aggregateEvent = new CheckSignUpCodeCompletedEvent(A<RequestInfo>(), false, 1, 0, "0", "0", null);
        var aggregateEvents = Enumerable.Repeat(aggregateEvent, _maxFailedCount + 1);
        var domainEvents = aggregateEvents.Select((p,
                index) => ADomainEvent<AppCodeAggregate, AppCodeId, CheckSignUpCodeCompletedEvent>(p, Sut.Version + index + 1))
            .ToList();
        Sut.ApplyEvents(domainEvents);

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(),
            0,
            _validPhoneCodeHash,
            0,
            _phoneNumber,
            "0",
            null));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeInvalid);
    }

    [Fact]
    public void CheckSignUpCode_With_Canceled_Code_Throws_Exception()
    {
        CreateAppCodeAggregate();
        var domainEvent = ADomainEvent<AppCodeAggregate, AppCodeId, AppCodeCanceledEvent>(Sut.Version + 1);
        Sut.ApplyEvents(new IDomainEvent[] { domainEvent });

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(),
            0,
            _validPhoneCodeHash,
            0,
            _phoneNumber,
            "0",
            null));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    }

    [Fact]
    public void CheckSignUpCode_With_Correct_PhoneCode_For_New_User()
    {
        CreateAppCodeAggregate();
        ApplySignInCodeChecked(isCodeValid: true, userId: 0);

        Sut.CheckSignUpCode(
            A<RequestInfo>(),
            0, _validPhoneCodeHash, 0, _phoneNumber, "0", null);

        Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<CheckSignUpCodeCompletedEvent>();
    }

    [Fact]
    public void CheckSignUpCode_With_Correct_PhoneCode_For_Old_User()
    {
        var oldUid = 1;
        CreateAppCodeAggregate(oldUid);
        ApplySignInCodeChecked(isCodeValid: true, userId: 0);

        Sut.CheckSignUpCode(A<RequestInfo>(), oldUid, _validPhoneCodeHash, 0, _phoneNumber, "0", null);

        var checkSignUpCodeCompletedEvent = Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<CheckSignUpCodeCompletedEvent>();
        checkSignUpCodeCompletedEvent.IsCodeValid.ShouldBeTrue();
        checkSignUpCodeCompletedEvent.UserId.ShouldBe(oldUid);
        checkSignUpCodeCompletedEvent.PhoneNumber.ShouldBe(_phoneNumber);
    }

    //[Fact]
    //public void CheckSignUpCode_With_Empty_PhoneCode_Throws_Exception()
    //{
    //    CreateAppCodeAggregate(expireMinutes: -5);

    //    var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(),
    //        0,
    //        string.Empty,
    //        0,
    //        _phoneNumber,
    //        "0",
    //        null));

    //    exception.Message.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeEmpty.Message);
    //}

    //[Fact]
    //public void CheckSignUpCode_With_Expire_PhoneCode_Throws_Exception()
    //{
    //    CreateAppCodeAggregate(expireMinutes: -5);

    //    var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(),
    //        0,
    //        _validPhoneCodeHash,
    //        0,
    //        _phoneNumber,
    //        "0",
    //        null));

    //    exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    //}

    //[Fact]
    //public void CheckSignUpCode_With_Invalid_PhoneCode()
    //{
    //    CreateAppCodeAggregate();

    //    Sut.CheckSignUpCode(A<RequestInfo>(), 0, _inValidPhoneCodeHash, 0, _phoneNumber, "0", null);

    //    var checkSignUpCodeCompletedEvent = Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<CheckSignUpCodeCompletedEvent>();
    //    checkSignUpCodeCompletedEvent.IsCodeValid.ShouldBeFalse();
    //}

    [Fact]
    public void CreateAppCode_Success()
    {
        Sut.CreateAppCode(A<RequestInfo>(), A<long>(), A<string>(), A<string>(), A<string>(), A<long>(), AppCodeType.SignInSmsCode);

        Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<AppCodeCreatedEvent>();
    }

    [Fact]
    public void CheckSignUpCode_Without_Verified_SignIn_Code_Throws_Exception()
    {
        CreateAppCodeAggregate();

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(), 0, _validPhoneCodeHash, 0, _phoneNumber, "0", null));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeInvalid);
    }

    [Fact]
    public void CheckSignUpCode_After_Invalid_SignIn_Code_Throws_Exception()
    {
        CreateAppCodeAggregate();
        ApplySignInCodeChecked(isCodeValid: false, userId: 0);

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(), 0, _validPhoneCodeHash, 0, _phoneNumber, "0", null));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeInvalid);
    }

    [Fact]
    public void CheckSignUpCode_Twice_Throws_Exception()
    {
        CreateAppCodeAggregate();
        ApplySignInCodeChecked(isCodeValid: true, userId: 0);
        ApplyEvent(new CheckSignUpCodeCompletedEvent(A<RequestInfo>(), true, 0, 0, _phoneNumber, "0", null));

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignUpCode(A<RequestInfo>(), 0, _validPhoneCodeHash, 0, _phoneNumber, "0", null));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    }

    [Fact]
    public void CheckSignInCode_After_Successful_SignIn_Throws_Exception()
    {
        CreateAppCodeAggregate(uid: 1);
        ApplySignInCodeChecked(isCodeValid: true, userId: 1);

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignInCode(A<RequestInfo>(), "0", 1));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    }

    [Fact]
    public void CheckSignInCode_For_SignUp_Can_Be_Checked_Again()
    {
        CreateAppCodeAggregate();
        ApplySignInCodeChecked(isCodeValid: true, userId: 0);

        Sut.CheckSignInCode(A<RequestInfo>(), "0", 0);

        Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<CheckSignInCodeCompletedEvent>().IsCodeValid.ShouldBeTrue();
    }

    [Fact]
    public void CheckSignInCode_Allows_Only_Max_Failed_Attempts()
    {
        CreateAppCodeAggregate(uid: 1);
        for (var i = 0; i < _maxFailedCount; i++)
        {
            ApplySignInCodeChecked(isCodeValid: false, userId: 1);
        }

        var exception = Assert.Throws<RpcException>(() => Sut.CheckSignInCode(A<RequestInfo>(), "0", 1));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeInvalid);
    }

    [Fact]
    public void ResendAppCode_Replaces_Code()
    {
        CreateAppCodeAggregate(uid: 1);
        ApplySignInCodeChecked(isCodeValid: false, userId: 1);

        Sut.ResendAppCode(A<RequestInfo>(), "12345");

        var resentEvent = Sut.UncommittedEvents.Single().AggregateEvent.ShouldBeOfType<AppCodeResentEvent>();
        resentEvent.Code.ShouldBe("12345");
        resentEvent.UserId.ShouldBe(1);
        resentEvent.PhoneNumber.ShouldBe(_phoneNumber);
        resentEvent.PhoneCodeHash.ShouldBe(_validPhoneCodeHash);
    }

    [Fact]
    public void Resent_Code_Is_Used_For_SignIn()
    {
        CreateAppCodeAggregate(uid: 1);
        ApplyEvent(new AppCodeResentEvent(A<RequestInfo>(), 1, _phoneNumber, "12345",
            DateTime.UtcNow.AddMinutes(5).ToTimestamp(), _validPhoneCodeHash, AppCodeType.SignInSmsCode));

        Sut.CheckSignInCode(A<RequestInfo>(), "0", 1);
        Sut.CheckSignInCode(A<RequestInfo>(), "12345", 1);

        var events = Sut.UncommittedEvents.Select(p => p.AggregateEvent).Cast<CheckSignInCodeCompletedEvent>().ToList();
        events[0].IsCodeValid.ShouldBeFalse();
        events[1].IsCodeValid.ShouldBeTrue();
    }

    [Fact]
    public void ResendAppCode_Exceeded_Max_Resend_Count_Throws_Exception()
    {
        CreateAppCodeAggregate(uid: 1);
        for (var i = 0; i < 3; i++)
        {
            ApplyEvent(new AppCodeResentEvent(A<RequestInfo>(), 1, _phoneNumber, "12345",
                DateTime.UtcNow.AddMinutes(5).ToTimestamp(), _validPhoneCodeHash, AppCodeType.SignInSmsCode));
        }

        var exception = Assert.Throws<RpcException>(() => Sut.ResendAppCode(A<RequestInfo>(), "54321"));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors406.SendCodeUnavailable);
    }

    [Fact]
    public void ResendAppCode_With_Canceled_Code_Throws_Exception()
    {
        CreateAppCodeAggregate(uid: 1);
        ApplyEvent(new AppCodeCanceledEvent(A<RequestInfo>(), _phoneNumber, _validPhoneCodeHash));

        var exception = Assert.Throws<RpcException>(() => Sut.ResendAppCode(A<RequestInfo>(), "54321"));

        exception.RpcError.ShouldBe(RpcErrors.RpcErrors400.PhoneCodeExpired);
    }

    [Fact]
    public void Snapshot_Keeps_Code_Usage_State()
    {
        var state = new AppCodeState();

        state.LoadSnapshot(new AppCodeSnapshot(1, 0, 0, _phoneNumber, _validPhoneCodeHash, "0", DateTime.UtcNow, 0, 0,
            AppCodeType.SignInSmsCode, Canceled: true, IsUsed: true, IsSignUpAllowed: true, ResendCount: 2));

        state.Canceled.ShouldBeTrue();
        state.IsUsed.ShouldBeTrue();
        state.IsSignUpAllowed.ShouldBeTrue();
        state.ResendCount.ShouldBe(2);
    }

    private void ApplySignInCodeChecked(bool isCodeValid, long userId)
    {
        ApplyEvent(new CheckSignInCodeCompletedEvent(A<RequestInfo>(), isCodeValid, userId));
    }

    private void ApplyEvent<TEvent>(TEvent aggregateEvent)
        where TEvent : IAggregateEvent<AppCodeAggregate, AppCodeId>
    {
        Sut.ApplyEvents(new IDomainEvent[]
        {
            new DomainEvent<AppCodeAggregate, AppCodeId, TEvent>(aggregateEvent,
                Metadata.Empty,
                DateTimeOffset.UtcNow,
                A<AppCodeId>(),
                Sut.Version + 1)
        });
    }

    private void CreateAppCodeAggregate(long uid = 0, int expireMinutes = 5)
    {
        var aggregateId = A<AppCodeId>();
        var appCodeCreatedEvent = new AppCodeCreatedEvent(A<RequestInfo>(),
            uid,
            _phoneNumber,
            "0",
            DateTime.UtcNow.AddMinutes(expireMinutes).ToTimestamp(),
            _validPhoneCodeHash,
            0, AppCodeType.SignInSmsCode);

        Sut.ApplyEvents(new IDomainEvent[]
        {
            new DomainEvent<AppCodeAggregate, AppCodeId, AppCodeCreatedEvent>(appCodeCreatedEvent,
                Metadata.Empty,
                DateTimeOffset.UtcNow,
                aggregateId,
                1)
        });
    }
}
