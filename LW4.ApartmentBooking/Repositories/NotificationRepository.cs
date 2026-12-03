using LW4.ApartmentBooking.Models;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    public interface INotificationRepository : IRepository<Notification>
    {
        Task<List<Notification>> GetByAgreementIdAsync(string agreementId);
    }

    public class NotificationRepository : MongoRepository<Notification>, INotificationRepository
    {
        public NotificationRepository(IMongoDatabase database)
            : base(database, CollectionNames.Notifications)
        {
        }

        public async Task<List<Notification>> GetByAgreementIdAsync(string agreementId)
        {
            if (!IsObjectId(agreementId))
                return new List<Notification>();

            return await Collection.Find(n => n.AgreementId == agreementId)
                .SortByDescending(n => n.SentAt)
                .ToListAsync();
        }
    }
}
