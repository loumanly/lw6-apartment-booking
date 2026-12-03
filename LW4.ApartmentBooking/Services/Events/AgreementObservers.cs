using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services.Notifications;

namespace LW4.ApartmentBooking.Services.Events
{
    // ЛР9. ConcreteObserver 1: журнал аудиту — кожна подія записується в agreementEvents
    public class AuditTrailObserver : IAgreementObserver
    {
        private readonly IAgreementEventRepository _events;

        public AuditTrailObserver(IAgreementEventRepository events)
        {
            _events = events;
        }

        public string Name => "AuditTrail";
        public string Description => "Записує подію в журнал аудиту угоди (колекція agreementEvents)";

        public Task UpdateAsync(AgreementEvent e)
        {
            return _events.CreateAsync(new AgreementEventRecord
            {
                AgreementId = e.AgreementId,
                ApartmentId = e.ApartmentId,
                EventType = e.Type,
                PreviousStatus = e.PreviousStatus,
                NewStatus = e.NewStatus,
                TotalPrice = e.TotalPrice,
                PenaltyAmount = e.PenaltyAmount,
                RefundAmount = e.RefundAmount,
                InitiatedBy = e.InitiatedBy,
                Description = Describe(e),
                OccurredAt = e.OccurredAt
            });
        }

        public static string Describe(AgreementEvent e) => e.Type switch
        {
            AgreementEventType.Created => $"Гість {e.GuestName} створив бронювання на {e.TotalPrice:0.00} грн",
            AgreementEventType.Confirmed => $"Бронювання підтверджено ({e.PreviousStatus} → {e.NewStatus})",
            AgreementEventType.Cancelled => $"Бронювання скасовано: штраф {e.PenaltyAmount ?? 0:0.00} грн, " +
                                            $"повернення {e.RefundAmount ?? 0:0.00} грн",
            _ => e.Type.ToString()
        };
    }

    // ЛР9. ConcreteObserver 2: автоматичне сповіщення гостя (використовує Bridge з ЛР8)
    public class GuestNotificationObserver : IAgreementObserver
    {
        private readonly INotificationService _notifications;

        public GuestNotificationObserver(INotificationService notifications)
        {
            _notifications = notifications;
        }

        public string Name => "GuestNotification";
        public string Description => "Надсилає гостю сповіщення про зміну статусу (email, або sms якщо email немає)";

        public Task UpdateAsync(AgreementEvent e)
        {
            NotificationType type = e.Type switch
            {
                AgreementEventType.Created => NotificationType.BookingCreated,
                AgreementEventType.Confirmed => NotificationType.BookingConfirmed,
                _ => NotificationType.BookingCancelled
            };
            return _notifications.SendSystemAsync(e.AgreementId, type, e.InitiatedBy);
        }
    }

    // ЛР9. ConcreteObserver 3: статистика квартири оновлюється інкрементально
    public class ApartmentStatsObserver : IAgreementObserver
    {
        private readonly IApartmentStatsRepository _stats;

        public ApartmentStatsObserver(IApartmentStatsRepository stats)
        {
            _stats = stats;
        }

        public string Name => "ApartmentStats";
        public string Description => "Оновлює лічильники та виручку квартири (колекція apartmentStats)";

        public Task UpdateAsync(AgreementEvent e) => _stats.ApplyAsync(e);
    }
}
