using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Services.Events;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Repositories
{
    // ЛР9: журнал подій угоди
    public interface IAgreementEventRepository : IRepository<AgreementEventRecord>
    {
        Task<List<AgreementEventRecord>> GetByAgreementIdAsync(string agreementId);
    }

    public class AgreementEventRepository : MongoRepository<AgreementEventRecord>, IAgreementEventRepository
    {
        public AgreementEventRepository(IMongoDatabase database)
            : base(database, CollectionNames.AgreementEvents)
        {
        }

        public async Task<List<AgreementEventRecord>> GetByAgreementIdAsync(string agreementId)
        {
            if (!IsObjectId(agreementId))
                return new List<AgreementEventRecord>();

            return await Collection.Find(e => e.AgreementId == agreementId)
                .SortBy(e => e.OccurredAt)
                .ToListAsync();
        }
    }

    // ЛР9: статистика квартири, що оновлюється атомарно ($inc + upsert)
    public interface IApartmentStatsRepository : IRepository<ApartmentStats>
    {
        Task<ApartmentStats> GetByApartmentIdAsync(string apartmentId);
        Task ApplyAsync(AgreementEvent e);
    }

    public class ApartmentStatsRepository : MongoRepository<ApartmentStats>, IApartmentStatsRepository
    {
        public ApartmentStatsRepository(IMongoDatabase database)
            : base(database, CollectionNames.ApartmentStats)
        {
        }

        public async Task<ApartmentStats> GetByApartmentIdAsync(string apartmentId)
        {
            if (!IsObjectId(apartmentId))
                return null;

            return await Collection.Find(s => s.ApartmentId == apartmentId).FirstOrDefaultAsync();
        }

        public async Task ApplyAsync(AgreementEvent e)
        {
            var u = Builders<ApartmentStats>.Update;
            UpdateDefinition<ApartmentStats> update = u.Combine(
                u.Set(s => s.LastEventType, e.Type),
                u.Set(s => s.LastEventAt, e.OccurredAt));

            update = e.Type switch
            {
                AgreementEventType.Created => u.Combine(update, u.Inc(s => s.BookingsCreated, 1)),
                AgreementEventType.Confirmed => u.Combine(update,
                    u.Inc(s => s.BookingsConfirmed, 1),
                    u.Inc(s => s.ConfirmedRevenue, e.TotalPrice)),
                AgreementEventType.Cancelled => u.Combine(update,
                    u.Inc(s => s.BookingsCancelled, 1),
                    u.Inc(s => s.ConfirmedRevenue, -e.TotalPrice),
                    u.Inc(s => s.PenaltyIncome, e.PenaltyAmount ?? 0),
                    u.Inc(s => s.RefundedAmount, e.RefundAmount ?? 0)),
                _ => update
            };

            await Collection.UpdateOneAsync(s => s.ApartmentId == e.ApartmentId, update,
                new UpdateOptions { IsUpsert = true });
        }
    }
}
