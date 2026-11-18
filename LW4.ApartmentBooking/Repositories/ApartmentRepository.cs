using LW4.ApartmentBooking.Models;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    public class ApartmentRepository : MongoRepository<Apartment>, IApartmentRepository
    {
        public ApartmentRepository(IMongoDatabase database)
            : base(database, CollectionNames.Apartments)
        {
        }

        public async Task<List<Apartment>> GetByLandlordIdAsync(string landlordId)
        {
            if (!IsObjectId(landlordId))
                return new List<Apartment>();

            return await Collection.Find(a => a.LandlordId == landlordId).ToListAsync();
        }

        public async Task<bool> ExistsByLandlordAsync(string landlordId)
        {
            if (!IsObjectId(landlordId))
                return false;

            return await Collection.CountDocumentsAsync(a => a.LandlordId == landlordId) > 0;
        }
    }
}
