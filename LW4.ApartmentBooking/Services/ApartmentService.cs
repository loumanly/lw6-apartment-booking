using AutoMapper;
using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;

namespace LW4.ApartmentBooking.Services
{
    public class ApartmentService : IApartmentService
    {
        private readonly IApartmentRepository _apartments;
        private readonly ILandlordRepository _landlords;
        private readonly IRentalAgreementRepository _agreements;
        private readonly IMapper _mapper;

        public ApartmentService(IApartmentRepository apartments, ILandlordRepository landlords,
            IRentalAgreementRepository agreements, IMapper mapper)
        {
            _apartments = apartments;
            _landlords = landlords;
            _agreements = agreements;
            _mapper = mapper;
        }

        public async Task<List<ApartmentResponseDto>> GetAllAsync()
        {
            return _mapper.Map<List<ApartmentResponseDto>>(await _apartments.GetAllAsync());
        }

        public async Task<ApartmentResponseDto> GetByIdAsync(string id)
        {
            return _mapper.Map<ApartmentResponseDto>(await GetExistingAsync(id));
        }

        public async Task<List<AgreementResponseDto>> GetAgreementsAsync(string apartmentId)
        {
            await GetExistingAsync(apartmentId);
            return _mapper.Map<List<AgreementResponseDto>>(await _agreements.GetByApartmentIdAsync(apartmentId));
        }

        public async Task<ApartmentResponseDto> CreateAsync(CreateApartmentDto dto)
        {
            await EnsureLandlordExistsAsync(dto.LandlordId);

            Apartment apartment = _mapper.Map<Apartment>(dto);
            await _apartments.CreateAsync(apartment);
            return _mapper.Map<ApartmentResponseDto>(apartment);
        }

        public async Task<ApartmentResponseDto> UpdateAsync(string id, UpdateApartmentDto dto)
        {
            Apartment apartment = await GetExistingAsync(id);
            await EnsureLandlordExistsAsync(dto.LandlordId);

            _mapper.Map(dto, apartment);
            await _apartments.UpdateAsync(apartment);
            return _mapper.Map<ApartmentResponseDto>(apartment);
        }

        public async Task DeleteAsync(string id)
        {
            await GetExistingAsync(id);

            if (await _agreements.ExistsByApartmentAsync(id))
                throw new ConflictException("Не можна видалити квартиру, для якої є угоди оренди");

            await _apartments.DeleteAsync(id);
        }

        private async Task<Apartment> GetExistingAsync(string id)
        {
            return await _apartments.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Квартиру з Id = {id} не знайдено");
        }

        private async Task EnsureLandlordExistsAsync(string landlordId)
        {
            if (await _landlords.GetByIdAsync(landlordId) == null)
                throw new NotFoundException($"Орендодавця з Id = {landlordId} не знайдено");
        }
    }
}
