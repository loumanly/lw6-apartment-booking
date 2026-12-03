namespace LW4.ApartmentBooking.Services.Notifications
{
    // Контакти одержувача, з яких кожен канал бере потрібну адресу
    public class NotificationRecipient
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
    }

    // Результат доставки: що саме і куди відправив канал
    public class ChannelDelivery
    {
        public string Channel { get; set; }
        public string Address { get; set; }
        public string Payload { get; set; }
        public int Length { get; set; }
        public int Parts { get; set; } = 1;
    }

    // Implementor (Bridge): спосіб доставки повідомлення.
    // Канал нічого не знає про бізнес-зміст повідомлення — лише як його оформити і куди надіслати.
    public interface INotificationChannel
    {
        string Name { get; }
        string ResolveAddress(NotificationRecipient recipient);
        ChannelDelivery Deliver(string address, string subject, string body);
    }

    // ConcreteImplementor 1: e-mail — повний текст із темою і підписом
    public class EmailChannel : INotificationChannel
    {
        public string Name => "email";

        public string ResolveAddress(NotificationRecipient r) =>
            string.IsNullOrWhiteSpace(r.Email)
                ? throw new InvalidOperationException("У гостя немає e-mail — оберіть sms або telegram")
                : r.Email;

        public ChannelDelivery Deliver(string address, string subject, string body)
        {
            string payload = $"To: {address}\nSubject: {subject}\n\n{body}\n\n--\nApartment Booking · служба підтримки";
            return new ChannelDelivery { Channel = Name, Address = address, Payload = payload, Length = payload.Length };
        }
    }

    // ConcreteImplementor 2: SMS — один рядок без теми, ліміт 160 символів на сегмент, максимум 2 сегменти
    public class SmsChannel : INotificationChannel
    {
        public const int SegmentLength = 160;
        public const int MaxSegments = 2;

        public string Name => "sms";

        public string ResolveAddress(NotificationRecipient r) =>
            string.IsNullOrWhiteSpace(r.Phone)
                ? throw new InvalidOperationException("У гостя немає номера телефону")
                : r.Phone;

        public ChannelDelivery Deliver(string address, string subject, string body)
        {
            string text = (subject + ": " + body).Replace("\n", " ");
            int max = SegmentLength * MaxSegments;
            if (text.Length > max)
                text = text[..(max - 1)] + "…";

            return new ChannelDelivery
            {
                Channel = Name,
                Address = address,
                Payload = text,
                Length = text.Length,
                Parts = (int)Math.Ceiling(text.Length / (double)SegmentLength)
            };
        }
    }

    // ConcreteImplementor 3: Telegram-бот — Markdown із жирною темою та емодзі
    public class TelegramChannel : INotificationChannel
    {
        public string Name => "telegram";

        public string ResolveAddress(NotificationRecipient r) =>
            string.IsNullOrWhiteSpace(r.Phone)
                ? throw new InvalidOperationException("Telegram прив'язується за номером телефону, а його немає")
                : "tg:" + r.Phone;

        public ChannelDelivery Deliver(string address, string subject, string body)
        {
            string payload = $"🏠 *{subject}*\n{body}";
            return new ChannelDelivery { Channel = Name, Address = address, Payload = payload, Length = payload.Length };
        }
    }
}
