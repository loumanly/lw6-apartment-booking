using LW4.ApartmentBooking.Models;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    public class UserRepository : MongoRepository<User>, IUserRepository
    {
        public UserRepository(IMongoDatabase database)
            : base(database, CollectionNames.Users)
        {
        }

        public async Task<User> GetByEmailAsync(string email)
        {
            return await Collection.Find(u => u.Email == email).FirstOrDefaultAsync();
        }

        public async Task<bool> AnyAdminAsync()
        {
            return await Collection.CountDocumentsAsync(u => u.Role == UserRole.Admin) > 0;
        }
    }
}
