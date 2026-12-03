using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;

namespace LW4.ApartmentBooking.Services.Events
{
    public class ObserverInfoDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
    }

    public class AgreementEventDto
    {
        public string Id { get; set; }
        public string AgreementId { get; set; }
        public AgreementEventType EventType { get; set; }
        public AgreementStatus? PreviousStatus { get; set; }
        public AgreementStatus NewStatus { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal? PenaltyAmount { get; set; }
        public decimal? RefundAmount { get; set; }
        public string Description { get; set; }
        public string InitiatedBy { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    public class ApartmentStatsDto
    {
        public string ApartmentId { get; set; }
        public int BookingsCreated { get; set; }
        public int BookingsConfirmed { get; set; }
        public int BookingsCancelled { get; set; }
        public decimal ConfirmedRevenue { get; set; }
        public decimal PenaltyIncome { get; set; }
        public decimal RefundedAmount { get; set; }
        public decimal NetRevenue { get; set; }
        public AgreementEventType? LastEventType { get; set; }
        public DateTime? LastEventAt { get; set; }
    }

    public interface IAgreementEventService
    {
        List<ObserverInfoDto> GetObservers();
        Task<List<AgreementEventDto>> GetByAgreementAsync(string agreementId, string currentUserId, bool isAdmin);
        Task<ApartmentStatsDto> GetApartmentStatsAsync(string apartmentId);
    }

    // ЛР9: читання результатів роботи спостерігачів (журнал і статистика)
    public class AgreementEventService : IAgreementEventService
    {
        private readonly IAgreementEventSubject _subject;
        private readonly IAgreementEventRepository _events;
        private readonly IApartmentStatsRepository _stats;
        private readonly IRentalAgreementRepository _agreements;
        private readonly IApartmentRepository _apartments;

        public AgreementEventService(IAgreementEventSubject subject, IAgreementEventRepository events,
            IApartmentStatsRepository stats, IRentalAgreementRepository agreements, IApartmentRepository apartments)
        {
            _subject = subject;
            _events = events;
            _stats = stats;
            _agreements = agreements;
            _apartments = apartments;
        }

        public List<ObserverInfoDto> GetObservers() => _subject.Observers
            .Select(o => new ObserverInfoDto { Name = o.Name, Description = o.Description })
            .ToList();

        public async Task<List<AgreementEventDto>> GetByAgreementAsync(string agreementId, string currentUserId, bool isAdmin)
        {
            RentalAgreement agreement = await _agreements.GetByIdAsync(agreementId)
                                        ?? throw new NotFoundException($"Угоду оренди з Id = {agreementId} не знайдено");
            if (!isAdmin && agreement.UserId != currentUserId)
                throw new ForbiddenException("Ця угода належить іншому користувачу");

            return (await _events.GetByAgreementIdAsync(agreementId)).Select(r => new AgreementEventDto
            {
                Id = r.Id, AgreementId = r.AgreementId, EventType = r.EventType, PreviousStatus = r.PreviousStatus,
                NewStatus = r.NewStatus, TotalPrice = r.TotalPrice, PenaltyAmount = r.PenaltyAmount,
                RefundAmount = r.RefundAmount, Description = r.Description, InitiatedBy = r.InitiatedBy,
                OccurredAt = r.OccurredAt
            }).ToList();
        }

        public async Task<ApartmentStatsDto> GetApartmentStatsAsync(string apartmentId)
        {
            Apartment apartment = await _apartments.GetByIdAsync(apartmentId)
                                  ?? throw new NotFoundException($"Квартиру з Id = {apartmentId} не знайдено");
            ApartmentStats s = await _stats.GetByApartmentIdAsync(apartment.Id) ?? new ApartmentStats();

            return new ApartmentStatsDto
            {
                ApartmentId = apartment.Id,
                BookingsCreated = s.BookingsCreated,
                BookingsConfirmed = s.BookingsConfirmed,
                BookingsCancelled = s.BookingsCancelled,
                ConfirmedRevenue = s.ConfirmedRevenue,
                PenaltyIncome = s.PenaltyIncome,
                RefundedAmount = s.RefundedAmount,
                NetRevenue = s.ConfirmedRevenue + s.PenaltyIncome,
                LastEventType = s.LastEventType,
                LastEventAt = s.LastEventAt
            };
        }
    }
}
