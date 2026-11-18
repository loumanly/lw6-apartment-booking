using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Mongo2Go;
using MongoDB.Driver;

namespace LW5.ApartmentBooking.IntegrationTests.Infrastructure
{
    // Піднімає API LW4 у пам'яті й замінює робочу MongoDB тимчасовим інстансом Mongo2Go
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        public const string DatabaseName = "ApartmentBookingIntegrationTestsDb";

        private MongoDbRunner _runner;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureServices(services =>
            {
                // 1. Запускаємо тимчасовий сервер MongoDB (окремий процес mongod на вільному порту)
                _runner = MongoDbRunner.Start(singleNodeReplSet: false);

                // 2. Видаляємо реєстрації робочої БД з Program.cs
                RemoveService<IMongoClient>(services);
                RemoveService<IMongoDatabase>(services);

                // 3. Реєструємо клієнт і базу даних Mongo2Go
                services.AddSingleton<IMongoClient>(_ => new MongoClient(_runner.ConnectionString));
                services.AddSingleton<IMongoDatabase>(sp =>
                    sp.GetRequiredService<IMongoClient>().GetDatabase(DatabaseName));

                // 4. Сідер тестових даних (викликається перед кожним тестом)
                services.AddSingleton<DatabaseSeeder>();
            });
        }

        private static void RemoveService<T>(IServiceCollection services)
        {
            ServiceDescriptor descriptor = services.SingleOrDefault(s => s.ServiceType == typeof(T));
            if (descriptor != null)
                services.Remove(descriptor);
        }

        // 5. Після завершення тестів зупиняємо mongod і видаляємо тимчасові файли
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _runner?.Dispose();
        }
    }
}
