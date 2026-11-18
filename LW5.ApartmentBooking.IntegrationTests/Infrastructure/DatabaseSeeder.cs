using LW4.ApartmentBooking.Models;
using MongoDB.Driver;

namespace LW5.ApartmentBooking.IntegrationTests.Infrastructure
{
    // Очищує колекції та записує фіксований набір даних перед кожним тестом
    public class DatabaseSeeder
    {
        // Фіксовані Id, щоб тести могли звертатися до конкретних документів
        public const string LandlordOlenaId = "6720a0000000000000000001";
        public const string LandlordAndriyId = "6720a0000000000000000002";
        public const string StudioId = "6720b0000000000000000001";      // має угоду → видалити не можна
        public const string OneRoomId = "6720b0000000000000000002";     // без угод
        public const string HouseId = "6720b0000000000000000003";       // IsAvailable = false
        public const string MissingId = "6720ffffffffffffffffffff";     // валідний ObjectId, якого немає в БД
        public const int ApartmentsCount = 3;

        private readonly IMongoDatabase _db;

        public DatabaseSeeder(IMongoDatabase db)
        {
            _db = db;
        }

        public IMongoCollection<Apartment> Apartments => _db.GetCollection<Apartment>(CollectionNames.Apartments);
        public IMongoCollection<Landlord> Landlords => _db.GetCollection<Landlord>(CollectionNames.Landlords);
        public IMongoCollection<RentalAgreement> Agreements => _db.GetCollection<RentalAgreement>(CollectionNames.RentalAgreements);

        public async Task SeedAsync()
        {
            // Очищення (користувачі admin/guest залишаються — їх створює DataSeeder під час старту застосунку)
            await Agreements.DeleteManyAsync(FilterDefinition<RentalAgreement>.Empty);
            await Apartments.DeleteManyAsync(FilterDefinition<Apartment>.Empty);
            await Landlords.DeleteManyAsync(FilterDefinition<Landlord>.Empty);

            await Landlords.InsertManyAsync(new[]
            {
                new Landlord { Id = LandlordOlenaId, FullName = "Олена Коваленко", Phone = "+380671234567",
                    Email = "olena.kovalenko@gmail.com", Rating = 4.8, RegisteredAt = new DateTime(2026, 3, 12, 0, 0, 0, DateTimeKind.Utc) },
                new Landlord { Id = LandlordAndriyId, FullName = "Андрій Мельник", Phone = "+380502223344",
                    Email = "a.melnyk@ukr.net", Rating = 4.5, RegisteredAt = new DateTime(2026, 5, 2, 0, 0, 0, DateTimeKind.Utc) }
            });

            await Apartments.InsertManyAsync(new[]
            {
                new Apartment { Id = StudioId, LandlordId = LandlordOlenaId, Title = "Затишна студія біля Ратуші",
                    City = "Львів", Address = "вул. Руська, 12", Type = ApartmentType.Studio, DailyRate = 1400m, MaxGuests = 2, IsAvailable = true },
                new Apartment { Id = OneRoomId, LandlordId = LandlordAndriyId, Title = "Однокімнатна квартира в центрі",
                    City = "Хмельницький", Address = "вул. Проскурівська, 40", Type = ApartmentType.OneRoom, DailyRate = 900m, MaxGuests = 3, IsAvailable = true },
                new Apartment { Id = HouseId, LandlordId = LandlordAndriyId, Title = "Будинок у Карпатах з каміном",
                    City = "Яремче", Address = "вул. Свободи, 7А", Type = ApartmentType.House, DailyRate = 4500m, MaxGuests = 8, IsAvailable = false }
            });

            DateTime checkIn = new DateTime(2026, 11, 5);
            await Agreements.InsertManyAsync(new[]
            {
                new RentalAgreement { ApartmentId = StudioId, GuestName = "Максим Бондаренко", GuestPhone = "+380661234567",
                    CheckIn = checkIn, CheckOut = checkIn.AddDays(3), GuestsCount = 2, TotalPrice = 5020m,
                    Status = AgreementStatus.Confirmed, CreatedAt = DateTime.UtcNow },
                new RentalAgreement { ApartmentId = StudioId, GuestName = "Тарас Гнатюк", GuestPhone = "+380952345678",
                    CheckIn = checkIn.AddDays(10), CheckOut = checkIn.AddDays(12), GuestsCount = 1, TotalPrice = 3480m,
                    Status = AgreementStatus.Cancelled, PenaltyAmount = 2800m, CreatedAt = DateTime.UtcNow }
            });
        }
    }
}
