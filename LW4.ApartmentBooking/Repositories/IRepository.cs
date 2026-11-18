using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Repositories
{
    // Базовий асинхронний CRUD для будь-якої колекції
    public interface IRepository<T> where T : class, IEntity
    {
        Task<List<T>> GetAllAsync();
        Task<T> GetByIdAsync(string id);
        Task CreateAsync(T entity);
        Task<bool> UpdateAsync(T entity);
        Task<bool> DeleteAsync(string id);
    }
}
