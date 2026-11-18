using AutoMapper;
using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;

namespace LW4.ApartmentBooking.Services
{
    public class RentalAgreementService : IRentalAgreementService
    {
        private readonly IRentalAgreementRepository _agreements;
        private readonly IApartmentRepository _apartments;
        private readonly IMapper _mapper;

        public RentalAgreementService(IRentalAgreementRepository agreements, IApartmentRepository apartments, IMapper mapper)
        {
            _agreements = agreements;
            _apartments = apartments;
            _mapper = mapper;
        }

        public async Task<List<AgreementResponseDto>> GetAllAsync()
        {
            return _mapper.Map<List<AgreementResponseDto>>(await _agreements.GetAllAsync());
        }

        public async Task<List<AgreementResponseDto>> GetByUserAsync(string userId)
        {
            return _mapper.Map<List<AgreementResponseDto>>(await _agreements.GetByUserIdAsync(userId));
        }

        public async Task<AgreementResponseDto> GetByIdAsync(string id, string currentUserId, bool isAdmin)
        {
            RentalAgreement agreement = await GetExistingAsync(id);

            if (!isAdmin && agreement.UserId != currentUserId)
                throw new ForbiddenException("Переглядати можна лише власні угоди");

            return _mapper.Map<AgreementResponseDto>(agreement);
        }

        public async Task<AgreementResponseDto> CreateAsync(CreateAgreementDto dto)
        {
            await EnsureApartmentExistsAsync(dto.ApartmentId);

            RentalAgreement agreement = _mapper.Map<RentalAgreement>(dto);
            agreement.CheckIn = dto.CheckIn.Date;
            agreement.CheckOut = dto.CheckOut.Date;
            agreement.CreatedAt = DateTime.UtcNow;

            await _agreements.CreateAsync(agreement);
            return _mapper.Map<AgreementResponseDto>(agreement);
        }

        public async Task<AgreementResponseDto> UpdateAsync(string id, UpdateAgreementDto dto)
        {
            RentalAgreement agreement = await GetExistingAsync(id);
            await EnsureApartmentExistsAsync(dto.ApartmentId);

            _mapper.Map(dto, agreement);   // Id, UserId, CreatedAt, PriceDetails зберігаються
            agreement.CheckIn = dto.CheckIn.Date;
            agreement.CheckOut = dto.CheckOut.Date;

            await _agreements.UpdateAsync(agreement);
            return _mapper.Map<AgreementResponseDto>(agreement);
        }

        public async Task DeleteAsync(string id)
        {
            await GetExistingAsync(id);
            await _agreements.DeleteAsync(id);
        }

        private async Task<RentalAgreement> GetExistingAsync(string id)
        {
            return await _agreements.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Угоду оренди з Id = {id} не знайдено");
        }

        private async Task EnsureApartmentExistsAsync(string apartmentId)
        {
            if (await _apartments.GetByIdAsync(apartmentId) == null)
                throw new NotFoundException($"Квартиру з Id = {apartmentId} не знайдено");
        }
    }
}
