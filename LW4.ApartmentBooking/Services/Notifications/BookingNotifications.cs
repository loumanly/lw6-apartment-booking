using System.Globalization;
using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Services.Notifications
{
    public enum NotificationType
    {
        BookingCreated,
        BookingConfirmed,
        BookingCancelled,
        CheckInReminder
    }

    // Дані угоди, потрібні для тексту повідомлення
    public class NotificationContext
    {
        public RentalAgreement Agreement { get; set; }
        public Apartment Apartment { get; set; }
        public NotificationRecipient Recipient { get; set; }
    }

    // Abstraction (Bridge): ЩО повідомляємо гостю. Тримає посилання на Implementor — КУДИ і ЯК доставити.
    // Тип повідомлення і канал змінюються незалежно: 4 типи × 3 канали = 12 комбінацій лише з 7 класів.
    public abstract class BookingNotification
    {
        protected static readonly CultureInfo Ua = CultureInfo.GetCultureInfo("uk-UA");
        protected readonly INotificationChannel Channel;

        protected BookingNotification(INotificationChannel channel)
        {
            Channel = channel ?? throw new ArgumentNullException(nameof(channel));
        }

        public abstract NotificationType Type { get; }

        // Чи має зміст повідомлення сенс для поточного стану угоди
        public abstract bool IsApplicable(AgreementStatus status);

        protected abstract string Subject(NotificationContext c);
        protected abstract string Body(NotificationContext c);

        // Операція абстракції: складає зміст і делегує доставку реалізації (каналу)
        public ChannelDelivery Send(NotificationContext context)
        {
            string address = Channel.ResolveAddress(context.Recipient);
            return Channel.Deliver(address, Subject(context), Body(context));
        }

        protected static string Period(RentalAgreement a) =>
            $"{a.CheckIn.ToString("dd.MM", Ua)}–{a.CheckOut.ToString("dd.MM.yyyy", Ua)}";

        protected static string Money(decimal v) => v.ToString("N2", Ua) + " грн";
    }

    // RefinedAbstraction 1: заявку створено
    public class BookingCreatedNotification : BookingNotification
    {
        public BookingCreatedNotification(INotificationChannel channel) : base(channel) { }
        public override NotificationType Type => NotificationType.BookingCreated;
        public override bool IsApplicable(AgreementStatus status) => status == AgreementStatus.PendingApproval;

        protected override string Subject(NotificationContext c) => "Заявку на бронювання отримано";

        protected override string Body(NotificationContext c) =>
            $"{c.Recipient.FullName}, ваша заявка на «{c.Apartment.Title}» ({Period(c.Agreement)}) " +
            $"очікує підтвердження власника. Дати заблоковано на 24 год. Сума: {Money(c.Agreement.TotalPrice)}.";
    }

    // RefinedAbstraction 2: бронювання підтверджено
    public class BookingConfirmedNotification : BookingNotification
    {
        public BookingConfirmedNotification(INotificationChannel channel) : base(channel) { }
        public override NotificationType Type => NotificationType.BookingConfirmed;
        public override bool IsApplicable(AgreementStatus status) => status == AgreementStatus.Confirmed;

        protected override string Subject(NotificationContext c) => "Бронювання підтверджено";

        protected override string Body(NotificationContext c) =>
            $"{c.Recipient.FullName}, бронювання «{c.Apartment.Title}» на {Period(c.Agreement)} підтверджено. " +
            $"Адреса: {c.Apartment.City}, {c.Apartment.Address}. До сплати: {Money(c.Agreement.TotalPrice)}. " +
            "Безкоштовне скасування — не пізніше ніж за 7 діб до заїзду.";
    }

    // RefinedAbstraction 3: бронювання скасовано
    public class BookingCancelledNotification : BookingNotification
    {
        public BookingCancelledNotification(INotificationChannel channel) : base(channel) { }
        public override NotificationType Type => NotificationType.BookingCancelled;
        public override bool IsApplicable(AgreementStatus status) => status == AgreementStatus.Cancelled;

        protected override string Subject(NotificationContext c) => "Бронювання скасовано";

        protected override string Body(NotificationContext c) =>
            $"{c.Recipient.FullName}, бронювання «{c.Apartment.Title}» ({Period(c.Agreement)}) скасовано. " +
            $"Штраф: {Money(c.Agreement.PenaltyAmount ?? 0)}, повернення: {Money(c.Agreement.RefundAmount ?? c.Agreement.TotalPrice)}.";
    }

    // RefinedAbstraction 4: нагадування про заїзд
    public class CheckInReminderNotification : BookingNotification
    {
        public CheckInReminderNotification(INotificationChannel channel) : base(channel) { }
        public override NotificationType Type => NotificationType.CheckInReminder;
        public override bool IsApplicable(AgreementStatus status) => status == AgreementStatus.Confirmed;

        protected override string Subject(NotificationContext c) => "Нагадування про заїзд";

        protected override string Body(NotificationContext c)
        {
            int days = (c.Agreement.CheckIn.Date - DateTime.Today).Days;
            string when = days switch { 0 => "сьогодні", 1 => "завтра", _ => $"через {days} дн." };
            return $"{c.Recipient.FullName}, заїзд у «{c.Apartment.Title}» {when} " +
                   $"({c.Agreement.CheckIn.ToString("dd.MM.yyyy", Ua)}) з 14:00. Адреса: {c.Apartment.City}, {c.Apartment.Address}.";
        }
    }
}
