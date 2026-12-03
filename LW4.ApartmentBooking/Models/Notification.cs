using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.ApartmentBooking.Models
{
    // ЛР8: журнал надісланих сповіщень (колекція notifications)
    public class Notification : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string AgreementId { get; set; }

        public string Type { get; set; }
        public string Channel { get; set; }
        public string Address { get; set; }
        public string Payload { get; set; }
        public int Length { get; set; }
        public int Parts { get; set; }
        public string SentBy { get; set; }
        public DateTime SentAt { get; set; }
    }
}
