using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services.Notifications;
using LW5.ApartmentBooking.UnitTests.Helpers;
using Moq;

namespace LW5.ApartmentBooking.UnitTests.Tests
{
    // ЛР8. Bridge: будь-який тип сповіщення працює з будь-яким каналом доставки
    public class NotificationBridgeTests
    {
        private static NotificationContext Context(AgreementStatus status) => new()
        {
            Agreement = TestData.Agreement(status, 20, 3, 5020m),
            Apartment = TestData.Studio(),
            Recipient = new NotificationRecipient { FullName = "Максим Бондаренко", Email = "guest@booking.ua", Phone = "+380661234567" }
        };

        public static IEnumerable<object[]> AllCombinations()
        {
            foreach (NotificationType type in Enum.GetValues<NotificationType>())
                foreach (string channel in new[] { "email", "sms", "telegram" })
                    yield return new object[] { type, channel };
        }

        private static INotificationChannel Channel(string name) => name switch
        {
            "email" => new EmailChannel(),
            "sms" => new SmsChannel(),
            _ => new TelegramChannel()
        };

        [Theory]
        [MemberData(nameof(AllCombinations))]
        public void Send_AnyTypeWithAnyChannel_DeliversThroughThatChannel(NotificationType type, string channelName)
        {
            BookingNotification notification = NotificationService.Compose(type, Channel(channelName));

            ChannelDelivery delivery = notification.Send(Context(AgreementStatus.Confirmed));

            Assert.Equal(channelName, delivery.Channel);
            Assert.Contains("Затишна студія біля Ратуші", delivery.Payload);
        }

        [Fact]
        public void EmailChannel_HasSubjectAndAddress()
        {
            ChannelDelivery d = new BookingConfirmedNotification(new EmailChannel()).Send(Context(AgreementStatus.Confirmed));

            Assert.Equal("guest@booking.ua", d.Address);
            Assert.StartsWith("To: guest@booking.ua\nSubject: Бронювання підтверджено", d.Payload);
        }

        [Fact]
        public void SmsChannel_IsSingleLineAndWithinTwoSegments()
        {
            ChannelDelivery d = new BookingConfirmedNotification(new SmsChannel()).Send(Context(AgreementStatus.Confirmed));

            Assert.Equal("+380661234567", d.Address);
            Assert.DoesNotContain("\n", d.Payload);
            Assert.True(d.Length <= SmsChannel.SegmentLength * SmsChannel.MaxSegments);
            Assert.InRange(d.Parts, 1, SmsChannel.MaxSegments);
        }

        [Fact]
        public void TelegramChannel_UsesMarkdownAndPhoneBinding()
        {
            ChannelDelivery d = new CheckInReminderNotification(new TelegramChannel()).Send(Context(AgreementStatus.Confirmed));

            Assert.Equal("tg:+380661234567", d.Address);
            Assert.StartsWith("🏠 *Нагадування про заїзд*", d.Payload);
        }

        [Fact]
        public async Task SendAsync_StatusMismatch_ThrowsConflictAndSavesNothing()
        {
            var agreements = new Mock<IRentalAgreementRepository>();
            var notifications = new Mock<INotificationRepository>();
            agreements.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.Confirmed, 20, 3, 5020m));

            var service = new NotificationService(agreements.Object, Mock.Of<IApartmentRepository>(), Mock.Of<IUserRepository>(),
                notifications.Object, new INotificationChannel[] { new EmailChannel(), new SmsChannel(), new TelegramChannel() });

            var dto = new SendNotificationDto { AgreementId = TestData.AgreementId, Type = NotificationType.BookingCancelled, Channel = "sms" };

            await Assert.ThrowsAsync<ConflictException>(() => service.SendAsync(dto, TestData.UserId, false));
            notifications.Verify(r => r.CreateAsync(It.IsAny<Notification>()), Times.Never);
        }

        [Fact]
        public async Task SendAsync_UnknownChannel_ThrowsBadRequest()
        {
            var service = new NotificationService(Mock.Of<IRentalAgreementRepository>(), Mock.Of<IApartmentRepository>(),
                Mock.Of<IUserRepository>(), Mock.Of<INotificationRepository>(), new INotificationChannel[] { new SmsChannel() });

            var dto = new SendNotificationDto { AgreementId = TestData.AgreementId, Type = NotificationType.BookingConfirmed, Channel = "viber" };

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => service.SendAsync(dto, TestData.UserId, false));
            Assert.Contains("viber", ex.Message);
        }
    }
}
