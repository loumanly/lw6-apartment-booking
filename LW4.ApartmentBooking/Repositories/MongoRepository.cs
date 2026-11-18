using LW4.ApartmentBooking.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    // Спільна реалізація CRUD через IMongoCollection<T>
    public abstract class MongoRepository<T> : IRepository<T> where T : class, IEntity
    {
        protected readonly IMongoCollection<T> Collection;

        protected MongoRepository(IMongoDatabase database, string collectionName)
        {
            Collection = database.GetCollection<T>(collectionName);
        }

        public async Task<List<T>> GetAllAsync()
        {
            return await Collection.Find(FilterDefinition<T>.Empty).ToListAsync();
        }

        public async Task<T> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
                return null;

            return await Collection.Find(ById(objectId)).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(T entity)
        {
            // Id генерується драйвером (ObjectId) і записується в entity.Id
            await Collection.InsertOneAsync(entity);
        }

        public async Task<bool> UpdateAsync(T entity)
        {
            if (!ObjectId.TryParse(entity.Id, out ObjectId objectId))
                return false;

            ReplaceOneResult result = await Collection.ReplaceOneAsync(ById(objectId), entity);
            return result.MatchedCount > 0;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
                return false;

            DeleteResult result = await Collection.DeleteOneAsync(ById(objectId));
            return result.DeletedCount > 0;
        }

        protected static FilterDefinition<T> ById(ObjectId id)
        {
            return Builders<T>.Filter.Eq("_id", id);
        }

        protected static bool IsObjectId(string id)
        {
            return ObjectId.TryParse(id, out _);
        }
    }
}
