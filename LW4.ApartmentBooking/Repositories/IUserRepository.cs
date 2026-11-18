using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User> GetByEmailAsync(string email);
        Task<bool> AnyAdminAsync();
    }
}
