using AutoMapper;
using LW4.ApartmentBooking.Mapping;
using LW4.ApartmentBooking.Models;

namespace LW5.ApartmentBooking.UnitTests.Helpers
{
    // Спільні тестові дані та справжній AutoMapper (мапінг — не зовнішня залежність, його не мокаємо)
    public static class TestData
    {
        public const string ApartmentId = "6718a1f2c3d4e5f6a7b8c9d0";
        public const string AgreementId = "6718a1f2c3d4e5f6a7b8c9e1";
        public const string UserId = "6718a1f2c3d4e5f6a7b8c9f2";
        public const string OtherUserId = "6718a1f2c3d4e5f6a7b8c9f3";

        public static IMapper CreateMapper()
        {
            var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
            return config.CreateMapper();
        }

        // Студія з LW4: 1400 грн/доба, до 2 гостей
        public static Apartment Studio(bool isAvailable = true)
        {
            return new Apartment
            {
                Id = ApartmentId,
                LandlordId = "6718a1f2c3d4e5f6a7b8c900",
                Title = "Затишна студія біля Ратуші",
                City = "Львів",
                Address = "вул. Руська, 12",
                Type = ApartmentType.Studio,
                DailyRate = 1400m,
                MaxGuests = 2,
                IsAvailable = isAvailable
            };
        }

        public static RentalAgreement Agreement(AgreementStatus status, int checkInInDays, int nights,
            decimal totalPrice, string userId = UserId)
        {
            DateTime checkIn = DateTime.Today.AddDays(checkInInDays);
            return new RentalAgreement
            {
                Id = AgreementId,
                ApartmentId = ApartmentId,
                UserId = userId,
                GuestName = "Максим Бондаренко",
                GuestPhone = "+380661234567",
                CheckIn = checkIn,
                CheckOut = checkIn.AddDays(nights),
                GuestsCount = 2,
                TotalPrice = totalPrice,
                Status = status,
                PriceDetails = new PriceBreakdown { Nights = nights, DailyRate = 1400m, TotalPrice = totalPrice }
            };
        }
    }
}
