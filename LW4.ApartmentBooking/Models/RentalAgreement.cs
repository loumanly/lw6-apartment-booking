using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.ApartmentBooking.Models
{
    public class RentalAgreement : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        // Зв'язок 1 квартира — * угод
        [BsonRepresentation(BsonType.ObjectId)]
        public string ApartmentId { get; set; }

        // Користувач, який створив бронювання (власник угоди)
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        public string GuestName { get; set; }
        public string GuestPhone { get; set; }

        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime CheckIn { get; set; }

        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime CheckOut { get; set; }

        public int GuestsCount { get; set; }
        public decimal TotalPrice { get; set; }
        public PriceBreakdown PriceDetails { get; set; }
        public AgreementStatus Status { get; set; } = AgreementStatus.PendingApproval;
        public DateTime CreatedAt { get; set; }
        public DateTime? LockedUntil { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public decimal? PenaltyAmount { get; set; }
        public decimal? RefundAmount { get; set; }
    }
}
