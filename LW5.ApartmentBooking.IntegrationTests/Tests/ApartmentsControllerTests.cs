using System.Net;
using System.Net.Http.Json;
using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.Models;
using LW5.ApartmentBooking.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace LW5.ApartmentBooking.IntegrationTests.Tests
{
    // Інтеграційні тести повного шляху: HttpClient → ApartmentsController → Service → Repository → MongoDB (Mongo2Go)
    public class ApartmentsControllerTests : BaseIntegrationTest
    {
        private const string Url = "/api/apartments";

        public ApartmentsControllerTests(CustomWebApplicationFactory factory) : base(factory)
        {
        }

        private static CreateApartmentDto NewApartment(string title = "Світла квартира біля парку")
        {
            return new CreateApartmentDto
            {
                LandlordId = DatabaseSeeder.LandlordOlenaId,
                Title = title,
                City = "Хмельницький",
                Address = "вул. Зарічанська, 10",
                Type = ApartmentType.TwoRoom,
                DailyRate = 1800m,
                MaxGuests = 4,
                IsAvailable = true
            };
        }

        // ------------------------------------------------------------
        // GET /api/apartments
        // ------------------------------------------------------------

        [Fact]
        public async Task GetAll_ReturnsSeededApartments()
        {
            // Act
            HttpResponseMessage response = await Client.GetAsync(Url);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            List<ApartmentResponseDto> items = await response.Content.ReadFromJsonAsync<List<ApartmentResponseDto>>(Json);
            Assert.Equal(DatabaseSeeder.ApartmentsCount, items.Count);
            Assert.Contains(items, a => a.Title == "Затишна студія біля Ратуші" && a.Type == ApartmentType.Studio);
        }

        // ------------------------------------------------------------
        // GET /api/apartments/{id}
        // ------------------------------------------------------------

        [Fact]
        public async Task GetById_ExistingId_ReturnsApartment()
        {
            // Act
            HttpResponseMessage response = await Client.GetAsync($"{Url}/{DatabaseSeeder.OneRoomId}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            ApartmentResponseDto item = await response.Content.ReadFromJsonAsync<ApartmentResponseDto>(Json);
            Assert.Equal(DatabaseSeeder.OneRoomId, item.Id);
            Assert.Equal("Хмельницький", item.City);
            Assert.Equal(900m, item.DailyRate);
        }

        [Fact]
        public async Task GetById_NonExistingId_ReturnsNotFound()
        {
            // Act
            HttpResponseMessage response = await Client.GetAsync($"{Url}/{DatabaseSeeder.MissingId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            ProblemDetails problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json);
            Assert.Contains("не знайдено", problem.Detail);
        }

        // ------------------------------------------------------------
        // POST /api/apartments
        // ------------------------------------------------------------

        [Fact]
        public async Task Create_ValidApartment_ReturnsCreatedAndSavesDocument()
        {
            // Arrange
            await LoginAsync();

            // Act
            HttpResponseMessage response = await Client.PostAsJsonAsync(Url, NewApartment(), Json);

            // Assert — відповідь
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            ApartmentResponseDto created = await response.Content.ReadFromJsonAsync<ApartmentResponseDto>(Json);
            Assert.False(string.IsNullOrWhiteSpace(created.Id));
            Assert.Equal($"/api/Apartments/{created.Id}", response.Headers.Location?.AbsolutePath);

            // Assert — документ справді збережено в тестовій MongoDB
            Apartment saved = await Db.Apartments.Find(a => a.Id == created.Id).FirstOrDefaultAsync();
            Assert.NotNull(saved);
            Assert.Equal("Світла квартира біля парку", saved.Title);
            Assert.Equal(DatabaseSeeder.ApartmentsCount + 1, await Db.Apartments.CountDocumentsAsync(FilterDefinition<Apartment>.Empty));
        }

        [Fact]
        public async Task Create_InvalidData_ReturnsBadRequestAndDoesNotSave()
        {
            // Arrange — ціна нижче 100 грн, місто з малої літери, адреса без «вул.»
            await LoginAsync();
            CreateApartmentDto dto = NewApartment();
            dto.DailyRate = 50m;
            dto.City = "львів";
            dto.Address = "Руська 12";

            // Act
            HttpResponseMessage response = await Client.PostAsJsonAsync(Url, dto, Json);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            ValidationProblemDetails problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
            Assert.True(problem.Errors.ContainsKey("DailyRate"));
            Assert.True(problem.Errors.ContainsKey("City"));
            Assert.True(problem.Errors.ContainsKey("Address"));
            Assert.Equal(DatabaseSeeder.ApartmentsCount, await Db.Apartments.CountDocumentsAsync(FilterDefinition<Apartment>.Empty));
        }

        [Fact]
        public async Task Create_UnknownLandlord_ReturnsNotFound()
        {
            // Arrange
            await LoginAsync();
            CreateApartmentDto dto = NewApartment();
            dto.LandlordId = DatabaseSeeder.MissingId;

            // Act
            HttpResponseMessage response = await Client.PostAsJsonAsync(Url, dto, Json);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Create_WithoutToken_ReturnsUnauthorized()
        {
            // Act — запит без входу в систему
            HttpResponseMessage response = await Client.PostAsJsonAsync(Url, NewApartment(), Json);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Create_AsRegularUser_ReturnsForbidden()
        {
            // Arrange — роль User не має права додавати квартири
            await LoginAsync("guest@booking.ua", "Guest12345!");

            // Act
            HttpResponseMessage response = await Client.PostAsJsonAsync(Url, NewApartment(), Json);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        // ------------------------------------------------------------
        // PUT /api/apartments/{id}
        // ------------------------------------------------------------

        [Fact]
        public async Task Update_ExistingApartment_ReturnsOkAndUpdatesDocument()
        {
            // Arrange
            await LoginAsync();
            var dto = new UpdateApartmentDto
            {
                LandlordId = DatabaseSeeder.LandlordAndriyId,
                Title = "Однокімнатна квартира після ремонту",
                City = "Хмельницький",
                Address = "вул. Проскурівська, 40",
                Type = ApartmentType.OneRoom,
                DailyRate = 1100m,
                MaxGuests = 3,
                IsAvailable = true
            };

            // Act
            HttpResponseMessage response = await Client.PutAsJsonAsync($"{Url}/{DatabaseSeeder.OneRoomId}", dto, Json);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Apartment saved = await Db.Apartments.Find(a => a.Id == DatabaseSeeder.OneRoomId).FirstOrDefaultAsync();
            Assert.Equal("Однокімнатна квартира після ремонту", saved.Title);
            Assert.Equal(1100m, saved.DailyRate);
        }

        [Fact]
        public async Task Update_NonExistingApartment_ReturnsNotFound()
        {
            // Arrange
            await LoginAsync();
            var dto = new UpdateApartmentDto
            {
                LandlordId = DatabaseSeeder.LandlordAndriyId, Title = "Квартира, якої немає", City = "Львів",
                Address = "вул. Руська, 1", Type = ApartmentType.Studio, DailyRate = 1000m, MaxGuests = 2
            };

            // Act
            HttpResponseMessage response = await Client.PutAsJsonAsync($"{Url}/{DatabaseSeeder.MissingId}", dto, Json);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // ------------------------------------------------------------
        // DELETE /api/apartments/{id}
        // ------------------------------------------------------------

        [Fact]
        public async Task Delete_ApartmentWithoutAgreements_ReturnsNoContentAndRemovesDocument()
        {
            // Arrange
            await LoginAsync();

            // Act
            HttpResponseMessage response = await Client.DeleteAsync($"{Url}/{DatabaseSeeder.OneRoomId}");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Null(await Db.Apartments.Find(a => a.Id == DatabaseSeeder.OneRoomId).FirstOrDefaultAsync());
            Assert.Equal(DatabaseSeeder.ApartmentsCount - 1, await Db.Apartments.CountDocumentsAsync(FilterDefinition<Apartment>.Empty));
        }

        [Fact]
        public async Task Delete_ApartmentWithAgreements_ReturnsConflictAndKeepsDocument()
        {
            // Arrange
            await LoginAsync();

            // Act
            HttpResponseMessage response = await Client.DeleteAsync($"{Url}/{DatabaseSeeder.StudioId}");

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.NotNull(await Db.Apartments.Find(a => a.Id == DatabaseSeeder.StudioId).FirstOrDefaultAsync());
        }

        [Fact]
        public async Task Delete_NonExistingApartment_ReturnsNotFound()
        {
            // Arrange
            await LoginAsync();

            // Act
            HttpResponseMessage response = await Client.DeleteAsync($"{Url}/{DatabaseSeeder.MissingId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // ------------------------------------------------------------
        // Бізнес-ендпойнти: розрахунок вартості та статистика
        // ------------------------------------------------------------

        [Fact]
        public async Task GetPriceQuote_SevenNights_ReturnsWeekDiscount()
        {
            // Act
            HttpResponseMessage response = await Client.GetAsync(
                $"{Url}/{DatabaseSeeder.StudioId}/price?checkIn=2026-12-01&checkOut=2026-12-08");

            // Assert — 7 × 1400 = 9800; знижка 10 % = 980; сервісний збір 882; прибирання 400
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            PriceCalculationDto price = await response.Content.ReadFromJsonAsync<PriceCalculationDto>(Json);
            Assert.Equal(7, price.Nights);
            Assert.Equal(10, price.DiscountPercent);
            Assert.Equal(10102m, price.TotalPrice);
        }

        [Fact]
        public async Task GetPriceQuote_CheckOutBeforeCheckIn_ReturnsBadRequest()
        {
            // Act
            HttpResponseMessage response = await Client.GetAsync(
                $"{Url}/{DatabaseSeeder.StudioId}/price?checkIn=2026-12-08&checkOut=2026-12-01");

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GetStatistics_StudioWithAgreements_ReturnsAggregatesFromDatabase()
        {
            // Arrange
            await LoginAsync();

            // Act
            HttpResponseMessage response = await Client.GetAsync($"{Url}/{DatabaseSeeder.StudioId}/statistics");

            // Assert — 1 підтверджена (5020) + 1 скасована зі штрафом 2800
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            BookingStatisticsDto stats = await response.Content.ReadFromJsonAsync<BookingStatisticsDto>(Json);
            Assert.Equal(2, stats.TotalBookings);
            Assert.Equal(1, stats.CancelledBookings);
            Assert.Equal(50.0, stats.CancellationRate);
            Assert.Equal(3.0, stats.AverageNights);
            Assert.Equal(7820m, stats.TotalRevenue);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        public async Task GetMonthlyRevenue_InvalidMonth_ReturnsBadRequest(int month)
        {
            // Arrange
            await LoginAsync();

            // Act
            HttpResponseMessage response = await Client.GetAsync(
                $"{Url}/{DatabaseSeeder.StudioId}/revenue?year=2026&month={month}");

            // Assert — ArgumentOutOfRangeException із сервісу → 400
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
