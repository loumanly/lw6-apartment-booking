using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using FluentValidation;
using LW4.ApartmentBooking.Data;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Filters;
using LW4.ApartmentBooking.Mapping;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services;
using LW4.ApartmentBooking.Services.Events;
using LW4.ApartmentBooking.Services.Export;
using LW4.ApartmentBooking.Services.Notifications;
using LW4.ApartmentBooking.Settings;
using LW4.ApartmentBooking.Validators;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// ---------- 0. ЛР6: порт від хостингу (Railway передає його у змінній PORT) ----------
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(int.Parse(port));
});

// ---------- 1. Налаштування з appsettings.json ----------
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection(MongoDbSettings.SectionName));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<SeedSettings>(builder.Configuration.GetSection(SeedSettings.SectionName));
JwtSettings jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>();

// ---------- 2. MongoDB ----------
MongoMappingConfig.Register();
builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.ConnectionString));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.DatabaseName));

// ---------- 3. Repository Layer (Scoped) ----------
builder.Services.AddScoped<ILandlordRepository, LandlordRepository>();
builder.Services.AddScoped<IApartmentRepository, ApartmentRepository>();
builder.Services.AddScoped<IRentalAgreementRepository, RentalAgreementRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// ---------- 4. Service Layer (Scoped) ----------
builder.Services.AddScoped<ILandlordService, LandlordService>();
builder.Services.AddScoped<IApartmentService, ApartmentService>();
builder.Services.AddScoped<IRentalAgreementService, RentalAgreementService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ---------- 4.1. ЛР7: Factory Method — creator'и документів угоди (формат обирається параметром запиту) ----------
builder.Services.AddScoped<AgreementDocumentCreator, TextDocumentCreator>();
builder.Services.AddScoped<AgreementDocumentCreator, CsvDocumentCreator>();
builder.Services.AddScoped<AgreementDocumentCreator, HtmlDocumentCreator>();
builder.Services.AddScoped<IAgreementExportService, AgreementExportService>();

// ---------- 4.2. ЛР8: Bridge — канали доставки (Implementor) для сповіщень (Abstraction) ----------
builder.Services.AddSingleton<INotificationChannel, EmailChannel>();
builder.Services.AddSingleton<INotificationChannel, SmsChannel>();
builder.Services.AddSingleton<INotificationChannel, TelegramChannel>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// ---------- 4.3. ЛР9: Observer — спостерігачі за подіями угоди (Subject — AgreementEventPublisher) ----------
builder.Services.AddScoped<IAgreementEventRepository, AgreementEventRepository>();
builder.Services.AddScoped<IApartmentStatsRepository, ApartmentStatsRepository>();
builder.Services.AddScoped<IAgreementObserver, AuditTrailObserver>();
builder.Services.AddScoped<IAgreementObserver, GuestNotificationObserver>();
builder.Services.AddScoped<IAgreementObserver, ApartmentStatsObserver>();
builder.Services.AddScoped<IAgreementEventSubject, AgreementEventPublisher>();
builder.Services.AddScoped<IAgreementEventService, AgreementEventService>();

// ---------- 5. AutoMapper, FluentValidation, обробка помилок ----------
builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
builder.Services.AddValidatorsFromAssemblyContaining<CreateBookingDtoValidator>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers(options => options.Filters.Add<FluentValidationFilter>())
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

// ---------- 6. JWT-автентифікація та авторизація за ролями ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = TokenService.CreateValidationParameters(jwtSettings, validateLifetime: true);
    });
builder.Services.AddAuthorization();

// ---------- 7. Swagger з підтримкою Bearer ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LW6 Apartment Booking API",
        Version = "v1",
        Description = "Трирівнева архітектура: Controller → Service → Repository → MongoDB"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Вставте access token (без слова Bearer)"
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

var app = builder.Build();

// Наповнення MongoDB тестовими даними (лише якщо колекції порожні)
await DataSeeder.SeedAsync(app.Services);

app.UseExceptionHandler();

// ЛР6: Swagger доступний і в Production (на Railway), а не лише в Development
app.UseSwagger();
app.UseSwaggerUI();

// ЛР6: корінь сайту веде на Swagger UI, /health — для перевірки, що сервіс живий
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", time = DateTime.UtcNow }))
   .WithTags("Health");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// ЛР5: робить клас Program видимим для WebApplicationFactory<Program> в інтеграційних тестах
public partial class Program { }
