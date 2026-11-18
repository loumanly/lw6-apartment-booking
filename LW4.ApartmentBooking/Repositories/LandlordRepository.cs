using LW4.ApartmentBooking.Models;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    public class LandlordRepository : MongoRepository<Landlord>, ILandlordRepository
    {
        public LandlordRepository(IMongoDatabase database)
            : base(database, CollectionNames.Landlords)
        {
        }

        public async Task<bool> EmailExistsAsync(string email, string exceptId = null)
        {
            FilterDefinition<Landlord> filter = Builders<Landlord>.Filter.Eq(l => l.Email, email);
            if (IsObjectId(exceptId))
                filter &= Builders<Landlord>.Filter.Ne(l => l.Id, exceptId);

            return await Collection.CountDocumentsAsync(filter) > 0;
        }
    }
}
