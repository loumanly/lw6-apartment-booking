using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Repositories
{
    public interface IRentalAgreementRepository : IRepository<RentalAgreement>
    {
        Task<List<RentalAgreement>> GetByApartmentIdAsync(string apartmentId);
        Task<List<RentalAgreement>> GetByUserIdAsync(string userId);
        Task<bool> ExistsByApartmentAsync(string apartmentId);

        // Перша угода, що займає дати: Confirmed або PendingApproval із чинним блокуванням
        Task<RentalAgreement> FindOverlapAsync(string apartmentId, DateTime checkIn, DateTime checkOut,
            DateTime nowUtc, string exceptId = null);
    }
}
