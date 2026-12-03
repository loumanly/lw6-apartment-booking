using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Services.Events
{
    // ЛР9. Observer: подія, яку суб'єкт розсилає всім підписаним спостерігачам
    public class AgreementEvent
    {
        public AgreementEventType Type { get; init; }
        public string AgreementId { get; init; }
        public string ApartmentId { get; init; }
        public string UserId { get; init; }
        public string GuestName { get; init; }
        public AgreementStatus? PreviousStatus { get; init; }
        public AgreementStatus NewStatus { get; init; }
        public decimal TotalPrice { get; init; }
        public decimal? PenaltyAmount { get; init; }
        public decimal? RefundAmount { get; init; }
        public string InitiatedBy { get; init; }
        public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

        public static AgreementEvent From(RentalAgreement agreement, AgreementEventType type,
            AgreementStatus? previousStatus, string initiatedBy) => new()
        {
            Type = type,
            AgreementId = agreement.Id,
            ApartmentId = agreement.ApartmentId,
            UserId = agreement.UserId,
            GuestName = agreement.GuestName,
            PreviousStatus = previousStatus,
            NewStatus = agreement.Status,
            TotalPrice = agreement.TotalPrice,
            PenaltyAmount = agreement.PenaltyAmount,
            RefundAmount = agreement.RefundAmount,
            InitiatedBy = initiatedBy
        };
    }

    // Observer: спостерігач, що реагує на зміну стану угоди
    public interface IAgreementObserver
    {
        string Name { get; }
        string Description { get; }
        Task UpdateAsync(AgreementEvent e);
    }

    // Результат сповіщення одного спостерігача
    public record ObserverOutcome(string Observer, bool Success, string Error = null);

    // Subject: керує списком спостерігачів і сповіщає їх про події
    public interface IAgreementEventSubject
    {
        IReadOnlyList<IAgreementObserver> Observers { get; }
        void Attach(IAgreementObserver observer);
        void Detach(IAgreementObserver observer);
        Task<IReadOnlyList<ObserverOutcome>> NotifyAsync(AgreementEvent e);
    }
}
