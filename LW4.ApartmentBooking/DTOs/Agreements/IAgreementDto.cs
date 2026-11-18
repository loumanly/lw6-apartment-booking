namespace LW4.ApartmentBooking.DTOs.Agreements
{
    // Спільні поля угоди для CRUD-DTO та DTO бронювання
    public interface IAgreementDto
    {
        string ApartmentId { get; }
        string GuestName { get; }
        string GuestPhone { get; }
        DateTime CheckIn { get; }
        DateTime CheckOut { get; }
        int GuestsCount { get; }
    }
}
