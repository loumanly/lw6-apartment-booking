using AutoMapper;
using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.DTOs.Auth;
using LW4.ApartmentBooking.DTOs.Landlords;
using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Mapping
{
    // Мапінг між DTO (API) і моделями документів MongoDB
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Landlord
            CreateMap<Landlord, LandlordResponseDto>();
            CreateMap<CreateLandlordDto, Landlord>();
            CreateMap<UpdateLandlordDto, Landlord>();

            // Apartment
            CreateMap<Apartment, ApartmentResponseDto>();
            CreateMap<CreateApartmentDto, Apartment>();
            CreateMap<UpdateApartmentDto, Apartment>();

            // RentalAgreement
            CreateMap<RentalAgreement, AgreementResponseDto>()
                .ForMember(d => d.Nights, o => o.MapFrom(s => (s.CheckOut.Date - s.CheckIn.Date).Days));
            CreateMap<CreateAgreementDto, RentalAgreement>();
            CreateMap<UpdateAgreementDto, RentalAgreement>();
            CreateMap<CreateBookingDto, RentalAgreement>();
            CreateMap<PriceBreakdown, PriceCalculationDto>();

            // User
            CreateMap<User, UserResponseDto>();
        }
    }
}
