using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.DTOs.Landlords;

namespace LW4.ApartmentBooking.Services
{
    public interface ILandlordService
    {
        Task<List<LandlordResponseDto>> GetAllAsync();
        Task<LandlordResponseDto> GetByIdAsync(string id);
        Task<List<ApartmentResponseDto>> GetApartmentsAsync(string landlordId);
        Task<LandlordResponseDto> CreateAsync(CreateLandlordDto dto);
        Task<LandlordResponseDto> UpdateAsync(string id, UpdateLandlordDto dto);
        Task DeleteAsync(string id);
    }
}
