using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.ApartmentBooking.Models
{
    public class Apartment : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        // Зв'язок 1 орендодавець — * квартир
        [BsonRepresentation(BsonType.ObjectId)]
        public string LandlordId { get; set; }

        public string Title { get; set; }
        public string City { get; set; }
        public string Address { get; set; }
        public ApartmentType Type { get; set; }
        public decimal DailyRate { get; set; }
        public int MaxGuests { get; set; }
        public bool IsAvailable { get; set; } = true;
    }
}
