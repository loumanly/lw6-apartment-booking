using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.DTOs.Apartments
{
    // Спільні поля Create/Update DTO — щоб правила валідації були в одному місці
    public interface IApartmentDto
    {
        string LandlordId { get; }
        string Title { get; }
        string City { get; }
        string Address { get; }
        ApartmentType Type { get; }
        decimal DailyRate { get; }
        int MaxGuests { get; }
    }
}
