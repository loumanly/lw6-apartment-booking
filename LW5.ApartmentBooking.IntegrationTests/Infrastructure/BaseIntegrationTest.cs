using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LW4.ApartmentBooking.DTOs.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace LW5.ApartmentBooking.IntegrationTests.Infrastructure
{
    // Базовий клас: спільна фабрика (IClassFixture), HttpClient і ініціалізація БД перед кожним тестом (IAsyncLifetime)
    public abstract class BaseIntegrationTest : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
    {
        // API серіалізує enum рядками ("Studio"), тому клієнт використовує ті самі налаштування
        protected static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        protected readonly HttpClient Client;
        protected readonly IServiceProvider Services;
        protected DatabaseSeeder Db => Services.GetRequiredService<DatabaseSeeder>();

        protected BaseIntegrationTest(CustomWebApplicationFactory factory)
        {
            Client = factory.CreateClient();
            Services = factory.Services;
        }

        // xUnit викликає перед кожним тестом: чистий і передбачуваний стан БД
        public async Task InitializeAsync()
        {
            await Db.SeedAsync();
        }

        public Task DisposeAsync() => Task.CompletedTask;

        // Вхід через справжній ендпойнт /api/auth/login і додавання Bearer-токена до клієнта
        protected async Task LoginAsync(string email = "admin@booking.ua", string password = "Admin12345!")
        {
            HttpResponseMessage response = await Client.PostAsJsonAsync("/api/auth/login",
                new LoginDto { Email = email, Password = password });
            response.EnsureSuccessStatusCode();

            AuthResponseDto auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(Json);
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        }
    }
}
