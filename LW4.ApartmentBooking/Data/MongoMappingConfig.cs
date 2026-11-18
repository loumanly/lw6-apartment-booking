using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

namespace LW4.ApartmentBooking.Data
{
    // Глобальні правила серіалізації документів MongoDB
    public static class MongoMappingConfig
    {
        private static bool _registered;

        public static void Register()
        {
            if (_registered)
                return;

            ConventionRegistry.Register("ApartmentBookingConventions", new ConventionPack
            {
                new CamelCaseElementNameConvention(),           // fullName, dailyRate ...
                new EnumRepresentationConvention(BsonType.String), // "Confirmed" замість 1
                new IgnoreExtraElementsConvention(true)
            }, _ => true);

            // Гроші — Decimal128, а не рядок
            BsonSerializer.RegisterSerializer(new DecimalSerializer(BsonType.Decimal128));
            BsonSerializer.RegisterSerializer(new NullableSerializer<decimal>(new DecimalSerializer(BsonType.Decimal128)));

            _registered = true;
        }
    }
}
