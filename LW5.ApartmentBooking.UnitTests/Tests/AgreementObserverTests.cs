using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services;
using LW4.ApartmentBooking.Services.Events;
using LW4.ApartmentBooking.Services.Notifications;
using LW5.ApartmentBooking.UnitTests.Helpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace LW5.ApartmentBooking.UnitTests.Tests
{
    // ЛР9. Observer: суб'єкт розсилає події угоди всім підписаним спостерігачам
    public class AgreementObserverTests
    {
        // Тестовий спостерігач, що запам'ятовує отримані події
        private class RecordingObserver : IAgreementObserver
        {
            private readonly bool _fail;
            public RecordingObserver(string name, bool fail = false) { Name = name; _fail = fail; }
            public string Name { get; }
            public string Description => "test";
            public List<AgreementEvent> Received { get; } = new();

            public Task UpdateAsync(AgreementEvent e)
            {
                if (_fail) throw new InvalidOperationException("SMTP недоступний");
                Received.Add(e);
                return Task.CompletedTask;
            }
        }

        private static AgreementEventPublisher Publisher(params IAgreementObserver[] observers)
            => new(observers, NullLogger<AgreementEventPublisher>.Instance);

        private static AgreementEvent Event(AgreementEventType type = AgreementEventType.Confirmed)
            => AgreementEvent.From(TestData.Agreement(AgreementStatus.Confirmed, 20, 3, 5020m), type,
                AgreementStatus.PendingApproval, TestData.UserId);

        // ================= Subject: Attach / Detach / Notify =================

        [Fact]
        public async Task NotifyAsync_AllAttachedObservers_ReceiveSameEvent()
        {
            var audit = new RecordingObserver("AuditTrail");
            var stats = new RecordingObserver("ApartmentStats");
            AgreementEventPublisher subject = Publisher(audit, stats);
            AgreementEvent e = Event();

            IReadOnlyList<ObserverOutcome> outcomes = await subject.NotifyAsync(e);

            Assert.Same(e, Assert.Single(audit.Received));
            Assert.Same(e, Assert.Single(stats.Received));
            Assert.All(outcomes, o => Assert.True(o.Success));
        }

        [Fact]
        public async Task Detach_Observer_NoLongerNotified()
        {
            var audit = new RecordingObserver("AuditTrail");
            var stats = new RecordingObserver("ApartmentStats");
            AgreementEventPublisher subject = Publisher(audit, stats);

            subject.Detach(stats);
            await subject.NotifyAsync(Event());

            Assert.Single(audit.Received);
            Assert.Empty(stats.Received);
            Assert.Equal(new[] { "AuditTrail" }, subject.Observers.Select(o => o.Name));
        }

        [Fact]
        public void Attach_SameObserverTwice_SubscribedOnce()
        {
            var audit = new RecordingObserver("AuditTrail");
            AgreementEventPublisher subject = Publisher();

            subject.Attach(audit);
            subject.Attach(audit);

            Assert.Single(subject.Observers);
        }

        [Fact]
        public async Task NotifyAsync_ObserverThrows_OthersStillNotifiedAndFailureReported()
        {
            var audit = new RecordingObserver("AuditTrail");
            var broken = new RecordingObserver("GuestNotification", fail: true);
            var stats = new RecordingObserver("ApartmentStats");
            AgreementEventPublisher subject = Publisher(audit, broken, stats);

            IReadOnlyList<ObserverOutcome> outcomes = await subject.NotifyAsync(Event());

            Assert.Single(audit.Received);
            Assert.Single(stats.Received);
            ObserverOutcome failed = Assert.Single(outcomes, o => !o.Success);
            Assert.Equal("GuestNotification", failed.Observer);
            Assert.Contains("SMTP", failed.Error);
        }

        [Fact]
        public void Constructor_DisabledInConfiguration_ObserverDetached()
        {
            IConfiguration config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    [AgreementEventPublisher.DisabledObserversKey + ":0"] = "GuestNotification"
                })
                .Build();

            var subject = new AgreementEventPublisher(
                new IAgreementObserver[] { new RecordingObserver("AuditTrail"), new RecordingObserver("GuestNotification") },
                NullLogger<AgreementEventPublisher>.Instance, config);

            Assert.Equal(new[] { "AuditTrail" }, subject.Observers.Select(o => o.Name));
        }

        // ================= BookingService публікує події =================

        private readonly Mock<IApartmentRepository> _apartmentRepo = new();
        private readonly Mock<IRentalAgreementRepository> _agreementRepo = new();
        private readonly RecordingObserver _spy = new("Spy");

        private BookingService Service() => new(_apartmentRepo.Object, _agreementRepo.Object,
            TestData.CreateMapper(), Publisher(_spy));

        [Fact]
        public async Task CreateBookingAsync_PublishesCreatedEvent()
        {
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());

            AgreementResponseDto dto = await Service().CreateBookingAsync(new CreateBookingDto
            {
                ApartmentId = TestData.ApartmentId,
                GuestName = "Максим Бондаренко",
                GuestPhone = "+380661234567",
                CheckIn = DateTime.Today.AddDays(30),
                CheckOut = DateTime.Today.AddDays(33),
                GuestsCount = 2
            }, TestData.UserId);

            AgreementEvent e = Assert.Single(_spy.Received);
            Assert.Equal(AgreementEventType.Created, e.Type);
            Assert.Null(e.PreviousStatus);
            Assert.Equal(AgreementStatus.PendingApproval, e.NewStatus);
            Assert.Equal(dto.TotalPrice, e.TotalPrice);
            Assert.Equal(TestData.UserId, e.InitiatedBy);
        }

        [Fact]
        public async Task ConfirmBookingAsync_PublishesConfirmedEventWithStatusTransition()
        {
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.PendingApproval, 20, 3, 5020m));

            await Service().ConfirmBookingAsync(TestData.AgreementId, "admin-id");

            AgreementEvent e = Assert.Single(_spy.Received);
            Assert.Equal(AgreementEventType.Confirmed, e.Type);
            Assert.Equal(AgreementStatus.PendingApproval, e.PreviousStatus);
            Assert.Equal(AgreementStatus.Confirmed, e.NewStatus);
            Assert.Equal("admin-id", e.InitiatedBy);
        }

        [Fact]
        public async Task CancelBookingAsync_PublishesCancelledEventWithPenaltyAndRefund()
        {
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.Confirmed, 3, 3, 5020m));

            CancellationResultDto result = await Service().CancelBookingAsync(TestData.AgreementId, TestData.UserId, false);

            AgreementEvent e = Assert.Single(_spy.Received);
            Assert.Equal(AgreementEventType.Cancelled, e.Type);
            Assert.Equal(result.PenaltyAmount, e.PenaltyAmount);
            Assert.Equal(result.RefundAmount, e.RefundAmount);
            Assert.Equal(5020m, e.PenaltyAmount + e.RefundAmount);
        }

        [Fact]
        public async Task ConfirmBookingAsync_InvalidStatus_NoEventPublished()
        {
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.Cancelled, 20, 3, 5020m));

            await Assert.ThrowsAnyAsync<Exception>(() => Service().ConfirmBookingAsync(TestData.AgreementId));

            Assert.Empty(_spy.Received);
        }

        // ================= Конкретні спостерігачі =================

        [Theory]
        [InlineData(AgreementEventType.Created, NotificationType.BookingCreated)]
        [InlineData(AgreementEventType.Confirmed, NotificationType.BookingConfirmed)]
        [InlineData(AgreementEventType.Cancelled, NotificationType.BookingCancelled)]
        public async Task GuestNotificationObserver_SendsMatchingNotification(AgreementEventType eventType, NotificationType expected)
        {
            var notifications = new Mock<INotificationService>();
            var observer = new GuestNotificationObserver(notifications.Object);

            await observer.UpdateAsync(Event(eventType));

            notifications.Verify(n => n.SendSystemAsync(TestData.AgreementId, expected, TestData.UserId), Times.Once);
        }

        [Fact]
        public async Task AuditTrailObserver_SavesRecordWithDescription()
        {
            var repo = new Mock<IAgreementEventRepository>();
            AgreementEventRecord saved = null;
            repo.Setup(r => r.CreateAsync(It.IsAny<AgreementEventRecord>()))
                .Callback<AgreementEventRecord>(r => saved = r)
                .Returns(Task.CompletedTask);

            await new AuditTrailObserver(repo.Object).UpdateAsync(Event());

            Assert.NotNull(saved);
            Assert.Equal(TestData.AgreementId, saved.AgreementId);
            Assert.Equal(AgreementEventType.Confirmed, saved.EventType);
            Assert.Equal("Бронювання підтверджено (PendingApproval → Confirmed)", saved.Description);
        }
    }
}
