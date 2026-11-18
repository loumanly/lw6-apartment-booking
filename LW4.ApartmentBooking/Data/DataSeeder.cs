using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace LW4.ApartmentBooking.Data
{
    // Початкове наповнення БД при першому запуску (дані з LW3 + адміністратор і тестовий користувач)
    public static class DataSeeder
    {
        public static async Task SeedAsync(IServiceProvider rootServices)
        {
            using IServiceScope scope = rootServices.CreateScope();
            IServiceProvider sp = scope.ServiceProvider;

            await CreateIndexesAsync(sp.GetRequiredService<IMongoDatabase>());

            SeedSettings seed = sp.GetRequiredService<IOptions<SeedSettings>>().Value;
            IUserRepository users = sp.GetRequiredService<IUserRepository>();
            IPasswordHasher<User> hasher = sp.GetRequiredService<IPasswordHasher<User>>();

            if (!await users.AnyAdminAsync())
                await CreateUserAsync(users, hasher, seed.AdminEmail, seed.AdminPassword, seed.AdminFullName, UserRole.Admin);

            User guest = await users.GetByEmailAsync(seed.UserEmail)
                         ?? await CreateUserAsync(users, hasher, seed.UserEmail, seed.UserPassword, seed.UserFullName, UserRole.User);

            ILandlordRepository landlords = sp.GetRequiredService<ILandlordRepository>();
            if ((await landlords.GetAllAsync()).Count > 0)
                return;   // дані вже є

            var olena = new Landlord { FullName = "Олена Коваленко", Phone = "+380671234567", Email = "olena.kovalenko@gmail.com", Rating = 4.8, RegisteredAt = new DateTime(2026, 3, 12, 7, 15, 0, DateTimeKind.Utc) };
            var andriy = new Landlord { FullName = "Андрій Петрович Мельник", Phone = "+380502223344", Email = "a.melnyk@ukr.net", Rating = 4.5, RegisteredAt = new DateTime(2026, 5, 2, 11, 40, 0, DateTimeKind.Utc) };
            var iryna = new Landlord { FullName = "Ірина Шевчук", Phone = "+380931112233", Email = "iryna.shevchuk@gmail.com", Rating = 4.9, RegisteredAt = new DateTime(2026, 7, 20, 6, 5, 0, DateTimeKind.Utc) };
            foreach (Landlord l in new[] { olena, andriy, iryna })
                await landlords.CreateAsync(l);

            IApartmentRepository apartments = sp.GetRequiredService<IApartmentRepository>();
            var studio = new Apartment { LandlordId = olena.Id, Title = "Затишна студія біля Ратуші", City = "Львів", Address = "вул. Руська, 12", Type = ApartmentType.Studio, DailyRate = 1400, MaxGuests = 2, IsAvailable = true };
            var twoRoom = new Apartment { LandlordId = olena.Id, Title = "Двокімнатна квартира з балконом", City = "Львів", Address = "просп. Свободи, 25/4", Type = ApartmentType.TwoRoom, DailyRate = 2300, MaxGuests = 4, IsAvailable = true };
            var oneRoom = new Apartment { LandlordId = andriy.Id, Title = "Однокімнатна квартира в центрі", City = "Хмельницький", Address = "вул. Проскурівська, 40", Type = ApartmentType.OneRoom, DailyRate = 900, MaxGuests = 3, IsAvailable = true };
            var house = new Apartment { LandlordId = iryna.Id, Title = "Будинок у Карпатах з каміном", City = "Яремче", Address = "вул. Свободи, 7А", Type = ApartmentType.House, DailyRate = 4500, MaxGuests = 8, IsAvailable = false };
            foreach (Apartment a in new[] { studio, twoRoom, oneRoom, house })
                await apartments.CreateAsync(a);

            // Дати відносно сьогодні, щоб сценарії скасування працювали в будь-який день
            DateTime today = DateTime.Today;
            DateTime now = DateTime.UtcNow;
            IRentalAgreementRepository agreements = sp.GetRequiredService<IRentalAgreementRepository>();

            await agreements.CreateAsync(NewAgreement(studio, guest, "Максим Бондаренко", "+380661234567",
                today.AddDays(20), today.AddDays(23), 2, AgreementStatus.Confirmed, now));   // скасування з поверненням 100%
            await agreements.CreateAsync(NewAgreement(oneRoom, guest, "Максим Бондаренко", "+380661234567",
                today.AddDays(3), today.AddDays(10), 1, AgreementStatus.Confirmed, now));    // скасування зі штрафом
            await agreements.CreateAsync(NewAgreement(twoRoom, null, "Тарас Гнатюк", "+380952345678",
                today.AddDays(-60), today.AddDays(-57), 3, AgreementStatus.Completed, now)); // завершена
        }

        private static RentalAgreement NewAgreement(Apartment apartment, User user, string guestName, string phone,
            DateTime checkIn, DateTime checkOut, int guests, AgreementStatus status, DateTime now)
        {
            int nights = (checkOut - checkIn).Days;
            decimal basePrice = nights * apartment.DailyRate;
            int discount = nights >= 30 ? 20 : nights >= 7 ? 10 : 0;
            decimal rental = basePrice - basePrice * discount / 100m;
            decimal serviceFee = Math.Round(rental * 0.10m, 2);

            var price = new PriceBreakdown
            {
                Nights = nights, DailyRate = apartment.DailyRate, BasePrice = basePrice,
                DiscountPercent = discount, DiscountAmount = basePrice - rental, RentalPrice = rental,
                CleaningFee = 400m, ServiceFee = serviceFee, TotalPrice = rental + 400m + serviceFee, CalculatedAt = now
            };

            return new RentalAgreement
            {
                ApartmentId = apartment.Id,
                UserId = user?.Id,
                GuestName = guestName,
                GuestPhone = phone,
                CheckIn = checkIn.Date,
                CheckOut = checkOut.Date,
                GuestsCount = guests,
                PriceDetails = price,
                TotalPrice = price.TotalPrice,
                Status = status,
                CreatedAt = now,
                ConfirmedAt = status == AgreementStatus.Confirmed ? now : null
            };
        }

        private static async Task<User> CreateUserAsync(IUserRepository users, IPasswordHasher<User> hasher,
            string email, string password, string fullName, UserRole role)
        {
            var user = new User { Email = email.ToLowerInvariant(), FullName = fullName, Role = role, CreatedAt = DateTime.UtcNow };
            user.PasswordHash = hasher.HashPassword(user, password);
            await users.CreateAsync(user);
            return user;
        }

        private static async Task CreateIndexesAsync(IMongoDatabase db)
        {
            // Унікальні email і індекс для пошуку перетину дат
            await db.GetCollection<User>(CollectionNames.Users).Indexes.CreateOneAsync(
                new CreateIndexModel<User>(Builders<User>.IndexKeys.Ascending(u => u.Email),
                    new CreateIndexOptions { Unique = true }));

            await db.GetCollection<Landlord>(CollectionNames.Landlords).Indexes.CreateOneAsync(
                new CreateIndexModel<Landlord>(Builders<Landlord>.IndexKeys.Ascending(l => l.Email),
                    new CreateIndexOptions { Unique = true }));

            await db.GetCollection<RentalAgreement>(CollectionNames.RentalAgreements).Indexes.CreateOneAsync(
                new CreateIndexModel<RentalAgreement>(Builders<RentalAgreement>.IndexKeys
                    .Ascending(r => r.ApartmentId).Ascending(r => r.CheckIn)));
        }
    }
}
