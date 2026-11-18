using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.DTOs.Apartments;

namespace LW4.ApartmentBooking.Services
{
    public interface IApartmentService
    {
        Task<List<ApartmentResponseDto>> GetAllAsync();
        Task<ApartmentResponseDto> GetByIdAsync(string id);
        Task<List<AgreementResponseDto>> GetAgreementsAsync(string apartmentId);
        Task<ApartmentResponseDto> CreateAsync(CreateApartmentDto dto);
        Task<ApartmentResponseDto> UpdateAsync(string id, UpdateApartmentDto dto);
        Task DeleteAsync(string id);
    }
}
