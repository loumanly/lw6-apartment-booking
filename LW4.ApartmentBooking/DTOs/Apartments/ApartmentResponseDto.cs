using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.DTOs.Apartments
{
    public class ApartmentResponseDto
    {
        public string Id { get; set; }
        public string LandlordId { get; set; }
        public string Title { get; set; }
        public string City { get; set; }
        public string Address { get; set; }
        public ApartmentType Type { get; set; }
        public decimal DailyRate { get; set; }
        public int MaxGuests { get; set; }
        public bool IsAvailable { get; set; }
    }
}
