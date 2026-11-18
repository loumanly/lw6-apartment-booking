namespace LW4.ApartmentBooking.DTOs.Agreements
{
    // Запит бізнес-задачі 1 «Створення заявки на бронювання»
    public class CreateBookingDto : IAgreementDto
    {
        public string ApartmentId { get; set; }
        public string GuestName { get; set; }
        public string GuestPhone { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int GuestsCount { get; set; }
    }
}
