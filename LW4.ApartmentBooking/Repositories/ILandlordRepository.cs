using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Repositories
{
    public interface ILandlordRepository : IRepository<Landlord>
    {
        Task<bool> EmailExistsAsync(string email, string exceptId = null);
    }
}
