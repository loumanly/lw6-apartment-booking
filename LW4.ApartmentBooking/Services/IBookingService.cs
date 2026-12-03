using LW4.ApartmentBooking.DTOs.Agreements;

namespace LW4.ApartmentBooking.Services
{
    // Бізнес-логіка бронювання (три задачі варіанту 1)
    public interface IBookingService
    {
        // Бізнес-задача 1. Створення заявки на бронювання
        Task<AgreementResponseDto> CreateBookingAsync(CreateBookingDto dto, string userId);

        // Бізнес-задача 2. Розрахунок вартості та знижок (фіксується в угоді)
        Task<PriceCalculationDto> CalculatePriceAsync(string agreementId, string currentUserId, bool isAdmin);

        // Бізнес-задача 2 (попередній розрахунок без збереження — для гостя перед бронюванням)
        Task<PriceCalculationDto> GetPriceQuoteAsync(string apartmentId, DateTime checkIn, DateTime checkOut);

        // Бізнес-задача 3. Скасування та політика повернення
        Task<CancellationResultDto> CancelBookingAsync(string agreementId, string currentUserId, bool isAdmin);

        // Підтвердження заявки власником/адміністратором (PendingApproval → Confirmed)
        Task<AgreementResponseDto> ConfirmBookingAsync(string agreementId, string confirmedBy = null);

        // ЛР5. Аналітика бронювань квартири (агрегація LINQ над колекцією угод)
        Task<BookingStatisticsDto> GetStatisticsAsync(string apartmentId);

        // ЛР5. Дохід квартири за місяць (оплачені угоди за датою заїзду)
        Task<decimal> GetMonthlyRevenueAsync(string apartmentId, int year, int month);
    }
}
