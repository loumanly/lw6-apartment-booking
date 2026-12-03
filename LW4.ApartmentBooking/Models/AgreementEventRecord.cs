using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.ApartmentBooking.Models
{
    // ЛР9. Observer: тип події життєвого циклу угоди оренди
    public enum AgreementEventType
    {
        Created,
        Confirmed,
        Cancelled
    }

    // ЛР9: журнал подій угоди (колекція agreementEvents), записує AuditTrailObserver
    public class AgreementEventRecord : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string AgreementId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string ApartmentId { get; set; }

        public AgreementEventType EventType { get; set; }
        public AgreementStatus? PreviousStatus { get; set; }
        public AgreementStatus NewStatus { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal? PenaltyAmount { get; set; }
        public decimal? RefundAmount { get; set; }
        public string InitiatedBy { get; set; }
        public string Description { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    // ЛР9: накопичувальна статистика квартири (колекція apartmentStats), оновлює ApartmentStatsObserver
    public class ApartmentStats : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string ApartmentId { get; set; }

        public int BookingsCreated { get; set; }
        public int BookingsConfirmed { get; set; }
        public int BookingsCancelled { get; set; }
        public decimal ConfirmedRevenue { get; set; }
        public decimal PenaltyIncome { get; set; }
        public decimal RefundedAmount { get; set; }
        public AgreementEventType? LastEventType { get; set; }
        public DateTime? LastEventAt { get; set; }
    }
}
