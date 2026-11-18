using LW4.ApartmentBooking.DTOs.Agreements;

namespace LW4.ApartmentBooking.Services
{
    // Звичайний CRUD угод (адміністрування)
    public interface IRentalAgreementService
    {
        Task<List<AgreementResponseDto>> GetAllAsync();
        Task<List<AgreementResponseDto>> GetByUserAsync(string userId);
        Task<AgreementResponseDto> GetByIdAsync(string id, string currentUserId, bool isAdmin);
        Task<AgreementResponseDto> CreateAsync(CreateAgreementDto dto);
        Task<AgreementResponseDto> UpdateAsync(string id, UpdateAgreementDto dto);
        Task DeleteAsync(string id);
    }
}
