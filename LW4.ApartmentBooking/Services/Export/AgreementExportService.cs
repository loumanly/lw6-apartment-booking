using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;

namespace LW4.ApartmentBooking.Services.Export
{
    public class ExportFormatDto
    {
        public string Format { get; set; }
        public string Description { get; set; }
    }

    public interface IAgreementExportService
    {
        IReadOnlyList<ExportFormatDto> GetFormats();
        Task<ExportedDocument> ExportAsync(string agreementId, string format, string currentUserId, bool isAdmin);
    }

    // Сервіс обирає ConcreteCreator за параметром запиту format і делегує йому створення документа.
    // Нові формати додаються новим класом-creator'ом і одним рядком у DI — сервіс і контролер не змінюються.
    public class AgreementExportService : IAgreementExportService
    {
        public const string DefaultFormat = "txt";

        private readonly IRentalAgreementRepository _agreements;
        private readonly IApartmentRepository _apartments;
        private readonly Dictionary<string, AgreementDocumentCreator> _creators;

        public AgreementExportService(IRentalAgreementRepository agreements, IApartmentRepository apartments,
            IEnumerable<AgreementDocumentCreator> creators)
        {
            _agreements = agreements;
            _apartments = apartments;
            _creators = creators.ToDictionary(c => c.Format, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlyList<ExportFormatDto> GetFormats()
        {
            return _creators.Values
                .Select(c => new ExportFormatDto { Format = c.Format, Description = c.Description })
                .ToList();
        }

        public async Task<ExportedDocument> ExportAsync(string agreementId, string format, string currentUserId, bool isAdmin)
        {
            string key = string.IsNullOrWhiteSpace(format) ? DefaultFormat : format.Trim();
            if (!_creators.TryGetValue(key, out AgreementDocumentCreator creator))
                throw new BadRequestException(
                    $"Формат «{key}» не підтримується. Доступні формати: {string.Join(", ", _creators.Keys)}");

            RentalAgreement agreement = await _agreements.GetByIdAsync(agreementId)
                                        ?? throw new NotFoundException($"Угоду оренди з Id = {agreementId} не знайдено");

            if (!isAdmin && agreement.UserId != currentUserId)
                throw new ForbiddenException("Ця угода належить іншому користувачу");

            Apartment apartment = await _apartments.GetByIdAsync(agreement.ApartmentId);

            var data = new AgreementDocumentData
            {
                AgreementId = agreement.Id,
                Status = agreement.Status,
                GuestName = agreement.GuestName,
                GuestPhone = agreement.GuestPhone,
                GuestsCount = agreement.GuestsCount,
                CheckIn = agreement.CheckIn,
                CheckOut = agreement.CheckOut,
                ApartmentTitle = apartment?.Title ?? "(квартиру видалено)",
                City = apartment?.City,
                Address = apartment?.Address,
                ApartmentType = apartment?.Type ?? default,
                Price = agreement.PriceDetails,
                TotalPrice = agreement.TotalPrice,
                GeneratedAt = DateTime.UtcNow
            };

            return creator.Export(data);
        }
    }
}
