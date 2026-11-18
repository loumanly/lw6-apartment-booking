using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Repositories
{
    public interface IApartmentRepository : IRepository<Apartment>
    {
        Task<List<Apartment>> GetByLandlordIdAsync(string landlordId);
        Task<bool> ExistsByLandlordAsync(string landlordId);
    }
}
