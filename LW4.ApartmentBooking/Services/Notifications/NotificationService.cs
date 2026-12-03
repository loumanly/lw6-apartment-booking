using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;

namespace LW4.ApartmentBooking.Services.Notifications
{
    public class SendNotificationDto
    {
        public string AgreementId { get; set; }
        public NotificationType Type { get; set; }
        public string Channel { get; set; }
    }

    public class NotificationDto
    {
        public string Id { get; set; }
        public string AgreementId { get; set; }
        public string Type { get; set; }
        public string Channel { get; set; }
        public string Address { get; set; }
        public string Payload { get; set; }
        public int Length { get; set; }
        public int Parts { get; set; }
        public DateTime SentAt { get; set; }
    }

    public class NotificationOptionsDto
    {
        public IReadOnlyList<string> Types { get; set; }
        public IReadOnlyList<string> Channels { get; set; }
    }

    public interface INotificationService
    {
        NotificationOptionsDto GetOptions();
        Task<NotificationDto> SendAsync(SendNotificationDto dto, string currentUserId, bool isAdmin);
        Task<List<NotificationDto>> GetByAgreementAsync(string agreementId, string currentUserId, bool isAdmin);

        // ЛР9: системне сповіщення (викликає GuestNotificationObserver), канал обирається автоматично
        Task<NotificationDto> SendSystemAsync(string agreementId, NotificationType type, string initiatedBy);
    }

    // Клієнт мосту: під час виконання поєднує абстракцію (тип повідомлення) з реалізацією (канал)
    public class NotificationService : INotificationService
    {
        private readonly IRentalAgreementRepository _agreements;
        private readonly IApartmentRepository _apartments;
        private readonly IUserRepository _users;
        private readonly INotificationRepository _notifications;
        private readonly Dictionary<string, INotificationChannel> _channels;

        public NotificationService(IRentalAgreementRepository agreements, IApartmentRepository apartments,
            IUserRepository users, INotificationRepository notifications, IEnumerable<INotificationChannel> channels)
        {
            _agreements = agreements;
            _apartments = apartments;
            _users = users;
            _notifications = notifications;
            _channels = channels.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
        }

        public NotificationOptionsDto GetOptions() => new()
        {
            Types = Enum.GetNames<NotificationType>(),
            Channels = _channels.Keys.ToList()
        };

        // Міст: абстракція отримує реалізацію через конструктор
        public static BookingNotification Compose(NotificationType type, INotificationChannel channel) => type switch
        {
            NotificationType.BookingCreated => new BookingCreatedNotification(channel),
            NotificationType.BookingConfirmed => new BookingConfirmedNotification(channel),
            NotificationType.BookingCancelled => new BookingCancelledNotification(channel),
            NotificationType.CheckInReminder => new CheckInReminderNotification(channel),
            _ => throw new BadRequestException($"Невідомий тип сповіщення {type}")
        };

        public async Task<NotificationDto> SendAsync(SendNotificationDto dto, string currentUserId, bool isAdmin)
        {
            if (string.IsNullOrWhiteSpace(dto.Channel) || !_channels.TryGetValue(dto.Channel.Trim(), out INotificationChannel channel))
                throw new BadRequestException(
                    $"Канал «{dto.Channel}» не підтримується. Доступні канали: {string.Join(", ", _channels.Keys)}");

            RentalAgreement agreement = await _agreements.GetByIdAsync(dto.AgreementId)
                                        ?? throw new NotFoundException($"Угоду оренди з Id = {dto.AgreementId} не знайдено");
            if (!isAdmin && agreement.UserId != currentUserId)
                throw new ForbiddenException("Ця угода належить іншому користувачу");

            BookingNotification notification = Compose(dto.Type, channel);
            if (!notification.IsApplicable(agreement.Status))
                throw new ConflictException(
                    $"Сповіщення {dto.Type} не відповідає стану угоди ({agreement.Status})");

            User user = string.IsNullOrEmpty(agreement.UserId) ? null : await _users.GetByIdAsync(agreement.UserId);
            return await DeliverAsync(agreement, user, notification, currentUserId);
        }

        public async Task<NotificationDto> SendSystemAsync(string agreementId, NotificationType type, string initiatedBy)
        {
            RentalAgreement agreement = await _agreements.GetByIdAsync(agreementId)
                                        ?? throw new NotFoundException($"Угоду оренди з Id = {agreementId} не знайдено");
            User user = string.IsNullOrEmpty(agreement.UserId) ? null : await _users.GetByIdAsync(agreement.UserId);

            // email, якщо гість зареєстрований з поштою, інакше — sms на телефон з угоди
            string channelName = string.IsNullOrWhiteSpace(user?.Email) ? "sms" : "email";
            if (!_channels.TryGetValue(channelName, out INotificationChannel channel))
                throw new BadRequestException($"Канал «{channelName}» не зареєстровано");

            return await DeliverAsync(agreement, user, Compose(type, channel), initiatedBy ?? "system");
        }

        private async Task<NotificationDto> DeliverAsync(RentalAgreement agreement, User user,
            BookingNotification notification, string sentBy)
        {
            Apartment apartment = await _apartments.GetByIdAsync(agreement.ApartmentId)
                                  ?? throw new NotFoundException($"Квартиру з Id = {agreement.ApartmentId} не знайдено");

            var context = new NotificationContext
            {
                Agreement = agreement,
                Apartment = apartment,
                Recipient = new NotificationRecipient { FullName = agreement.GuestName, Email = user?.Email, Phone = agreement.GuestPhone }
            };

            ChannelDelivery delivery;
            try
            {
                delivery = notification.Send(context);
            }
            catch (InvalidOperationException ex)
            {
                throw new BadRequestException(ex.Message);
            }

            var record = new Notification
            {
                AgreementId = agreement.Id,
                Type = notification.Type.ToString(),
                Channel = delivery.Channel,
                Address = delivery.Address,
                Payload = delivery.Payload,
                Length = delivery.Length,
                Parts = delivery.Parts,
                SentBy = sentBy,
                SentAt = DateTime.UtcNow
            };
            await _notifications.CreateAsync(record);
            return ToDto(record);
        }

        public async Task<List<NotificationDto>> GetByAgreementAsync(string agreementId, string currentUserId, bool isAdmin)
        {
            RentalAgreement agreement = await _agreements.GetByIdAsync(agreementId)
                                        ?? throw new NotFoundException($"Угоду оренди з Id = {agreementId} не знайдено");
            if (!isAdmin && agreement.UserId != currentUserId)
                throw new ForbiddenException("Ця угода належить іншому користувачу");

            return (await _notifications.GetByAgreementIdAsync(agreementId)).Select(ToDto).ToList();
        }

        private static NotificationDto ToDto(Notification n) => new()
        {
            Id = n.Id, AgreementId = n.AgreementId, Type = n.Type, Channel = n.Channel, Address = n.Address,
            Payload = n.Payload, Length = n.Length, Parts = n.Parts, SentAt = n.SentAt
        };
    }
}
