using LW4.ApartmentBooking.Models;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    public class RentalAgreementRepository : MongoRepository<RentalAgreement>, IRentalAgreementRepository
    {
        public RentalAgreementRepository(IMongoDatabase database)
            : base(database, CollectionNames.RentalAgreements)
        {
        }

        public async Task<List<RentalAgreement>> GetByApartmentIdAsync(string apartmentId)
        {
            if (!IsObjectId(apartmentId))
                return new List<RentalAgreement>();

            return await Collection.Find(r => r.ApartmentId == apartmentId)
                .SortBy(r => r.CheckIn)
                .ToListAsync();
        }

        public async Task<List<RentalAgreement>> GetByUserIdAsync(string userId)
        {
            if (!IsObjectId(userId))
                return new List<RentalAgreement>();

            return await Collection.Find(r => r.UserId == userId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> ExistsByApartmentAsync(string apartmentId)
        {
            if (!IsObjectId(apartmentId))
                return false;

            return await Collection.CountDocumentsAsync(r => r.ApartmentId == apartmentId) > 0;
        }

        public async Task<RentalAgreement> FindOverlapAsync(string apartmentId, DateTime checkIn, DateTime checkOut,
            DateTime nowUtc, string exceptId = null)
        {
            FilterDefinitionBuilder<RentalAgreement> f = Builders<RentalAgreement>.Filter;

            // Інтервали [checkIn; checkOut) перетинаються, якщо r.CheckIn < checkOut і r.CheckOut > checkIn
            FilterDefinition<RentalAgreement> filter =
                f.Eq(r => r.ApartmentId, apartmentId) &
                f.Lt(r => r.CheckIn, checkOut.Date) &
                f.Gt(r => r.CheckOut, checkIn.Date) &
                (f.Eq(r => r.Status, AgreementStatus.Confirmed) |
                 (f.Eq(r => r.Status, AgreementStatus.PendingApproval) & f.Gt(r => r.LockedUntil, (DateTime?)nowUtc)));

            if (IsObjectId(exceptId))
                filter &= f.Ne(r => r.Id, exceptId);

            return await Collection.Find(filter).FirstOrDefaultAsync();
        }
    }
}
