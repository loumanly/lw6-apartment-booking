using AutoMapper;
using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.DTOs.Landlords;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;

namespace LW4.ApartmentBooking.Services
{
    public class LandlordService : ILandlordService
    {
        private readonly ILandlordRepository _landlords;
        private readonly IApartmentRepository _apartments;
        private readonly IMapper _mapper;

        public LandlordService(ILandlordRepository landlords, IApartmentRepository apartments, IMapper mapper)
        {
            _landlords = landlords;
            _apartments = apartments;
            _mapper = mapper;
        }

        public async Task<List<LandlordResponseDto>> GetAllAsync()
        {
            return _mapper.Map<List<LandlordResponseDto>>(await _landlords.GetAllAsync());
        }

        public async Task<LandlordResponseDto> GetByIdAsync(string id)
        {
            return _mapper.Map<LandlordResponseDto>(await GetExistingAsync(id));
        }

        public async Task<List<ApartmentResponseDto>> GetApartmentsAsync(string landlordId)
        {
            await GetExistingAsync(landlordId);
            return _mapper.Map<List<ApartmentResponseDto>>(await _apartments.GetByLandlordIdAsync(landlordId));
        }

        public async Task<LandlordResponseDto> CreateAsync(CreateLandlordDto dto)
        {
            string email = dto.Email.Trim().ToLowerInvariant();
            if (await _landlords.EmailExistsAsync(email))
                throw new ConflictException($"Орендодавець з email {email} вже існує");

            Landlord landlord = _mapper.Map<Landlord>(dto);
            landlord.Email = email;
            landlord.RegisteredAt = DateTime.UtcNow;

            await _landlords.CreateAsync(landlord);
            return _mapper.Map<LandlordResponseDto>(landlord);
        }

        public async Task<LandlordResponseDto> UpdateAsync(string id, UpdateLandlordDto dto)
        {
            Landlord landlord = await GetExistingAsync(id);

            string email = dto.Email.Trim().ToLowerInvariant();
            if (await _landlords.EmailExistsAsync(email, id))
                throw new ConflictException($"Орендодавець з email {email} вже існує");

            _mapper.Map(dto, landlord);   // Id і RegisteredAt не змінюються
            landlord.Email = email;

            await _landlords.UpdateAsync(landlord);
            return _mapper.Map<LandlordResponseDto>(landlord);
        }

        public async Task DeleteAsync(string id)
        {
            await GetExistingAsync(id);

            if (await _apartments.ExistsByLandlordAsync(id))
                throw new ConflictException("Не можна видалити орендодавця, у якого є квартири");

            await _landlords.DeleteAsync(id);
        }

        private async Task<Landlord> GetExistingAsync(string id)
        {
            return await _landlords.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Орендодавця з Id = {id} не знайдено");
        }
    }
}
