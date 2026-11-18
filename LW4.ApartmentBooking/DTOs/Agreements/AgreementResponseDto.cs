using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.DTOs.Agreements
{
    public class AgreementResponseDto
    {
        public string Id { get; set; }
        public string ApartmentId { get; set; }
        public string UserId { get; set; }
        public string GuestName { get; set; }
        public string GuestPhone { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int Nights { get; set; }
        public int GuestsCount { get; set; }
        public decimal TotalPrice { get; set; }
        public PriceCalculationDto PriceDetails { get; set; }
        public AgreementStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LockedUntil { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public decimal? PenaltyAmount { get; set; }
        public decimal? RefundAmount { get; set; }
    }
}
