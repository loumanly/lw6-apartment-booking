using AutoMapper;
using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services.Events;

namespace LW4.ApartmentBooking.Services
{
    public class BookingService : IBookingService
    {
        private readonly IApartmentRepository _apartments;
        private readonly IRentalAgreementRepository _agreements;
        private readonly IMapper _mapper;
        private readonly IAgreementEventSubject _events;   // ЛР9. Observer: суб'єкт подій угоди

        public BookingService(IApartmentRepository apartments, IRentalAgreementRepository agreements, IMapper mapper,
            IAgreementEventSubject events = null)
        {
            _apartments = apartments;
            _agreements = agreements;
            _mapper = mapper;
            _events = events;
        }

        // ---------- Бізнес-задача 1 ----------
        public async Task<AgreementResponseDto> CreateBookingAsync(CreateBookingDto dto, string userId)
        {
            // 1) завантаження сутностей
            Apartment apartment = await GetApartmentAsync(dto.ApartmentId);

            // 2) перевірки стану, часових меж і числових обмежень
            if (!apartment.IsAvailable)
                throw new ConflictException("Квартира зараз недоступна для бронювання (IsAvailable = false)");

            DateTime checkIn = dto.CheckIn.Date;
            DateTime checkOut = dto.CheckOut.Date;
            EnsureValidDates(checkIn, checkOut);

            if (checkIn < DateTime.Today)
                throw new BadRequestException("Дата заїзду не може бути в минулому");

            if (dto.GuestsCount > apartment.MaxGuests)
                throw new ConflictException(
                    $"Кількість гостей ({dto.GuestsCount}) перевищує максимальну для цієї квартири ({apartment.MaxGuests})");

            DateTime now = DateTime.UtcNow;
            RentalAgreement overlap = await _agreements.FindOverlapAsync(apartment.Id, checkIn, checkOut, now);
            if (overlap != null)
                throw new ConflictException(
                    $"Обрані дати перетинаються з угодою {overlap.Id} " +
                    $"({overlap.CheckIn:dd.MM.yyyy}–{overlap.CheckOut:dd.MM.yyyy}, {overlap.Status})");

            // 3) розрахунок і зміна стану
            RentalAgreement agreement = _mapper.Map<RentalAgreement>(dto);
            agreement.ApartmentId = apartment.Id;
            agreement.UserId = userId;
            agreement.CheckIn = checkIn;
            agreement.CheckOut = checkOut;
            agreement.Status = AgreementStatus.PendingApproval;
            agreement.CreatedAt = now;
            agreement.LockedUntil = now.AddHours(BookingPolicy.LockHours);
            agreement.PriceDetails = CalculateBreakdown(apartment.DailyRate, checkIn, checkOut, now);
            agreement.TotalPrice = agreement.PriceDetails.TotalPrice;

            // 4) збереження
            await _agreements.CreateAsync(agreement);

            // 5) ЛР9: сповіщення спостерігачів про нову угоду
            await PublishAsync(agreement, AgreementEventType.Created, null, userId);
            return _mapper.Map<AgreementResponseDto>(agreement);
        }

        // ---------- Бізнес-задача 2 ----------
        public async Task<PriceCalculationDto> CalculatePriceAsync(string agreementId, string currentUserId, bool isAdmin)
        {
            RentalAgreement agreement = await GetAgreementAsync(agreementId);
            EnsureOwnerOrAdmin(agreement, currentUserId, isAdmin);

            if (agreement.Status == AgreementStatus.Cancelled || agreement.Status == AgreementStatus.Completed)
                throw new ConflictException($"Не можна перерахувати вартість угоди у статусі {agreement.Status}");

            Apartment apartment = await GetApartmentAsync(agreement.ApartmentId);

            PriceBreakdown breakdown = CalculateBreakdown(apartment.DailyRate, agreement.CheckIn, agreement.CheckOut, DateTime.UtcNow);
            agreement.PriceDetails = breakdown;
            agreement.TotalPrice = breakdown.TotalPrice;   // підсумкова сума фіксується в угоді

            await _agreements.UpdateAsync(agreement);
            return _mapper.Map<PriceCalculationDto>(breakdown);
        }

        public async Task<PriceCalculationDto> GetPriceQuoteAsync(string apartmentId, DateTime checkIn, DateTime checkOut)
        {
            Apartment apartment = await GetApartmentAsync(apartmentId);
            EnsureValidDates(checkIn.Date, checkOut.Date);

            PriceBreakdown breakdown = CalculateBreakdown(apartment.DailyRate, checkIn.Date, checkOut.Date, DateTime.UtcNow);
            return _mapper.Map<PriceCalculationDto>(breakdown);
        }

        // ---------- Бізнес-задача 3 ----------
        public async Task<CancellationResultDto> CancelBookingAsync(string agreementId, string currentUserId, bool isAdmin)
        {
            RentalAgreement agreement = await GetAgreementAsync(agreementId);
            EnsureOwnerOrAdmin(agreement, currentUserId, isAdmin);

            if (agreement.Status != AgreementStatus.Confirmed)
                throw new ConflictException(
                    $"Скасувати можна лише угоду у статусі Confirmed (поточний: {agreement.Status})");

            int daysBefore = (agreement.CheckIn.Date - DateTime.Today).Days;
            if (daysBefore < 0)
                throw new ConflictException("Проживання вже розпочалося, угоду не можна скасувати");

            decimal dailyRate = agreement.PriceDetails?.DailyRate
                                ?? (await GetApartmentAsync(agreement.ApartmentId)).DailyRate;

            decimal penalty = 0;
            string policy = $"До заїзду {BookingPolicy.FreeCancellationDays}+ діб — повернення 100%";
            if (daysBefore < BookingPolicy.FreeCancellationDays)
            {
                penalty = Math.Min(BookingPolicy.PenaltyNights * dailyRate, agreement.TotalPrice);
                policy = $"До заїзду менше {BookingPolicy.FreeCancellationDays} діб — утримано штраф " +
                         $"у розмірі вартості перших {BookingPolicy.PenaltyNights} діб";
            }

            decimal refund = agreement.TotalPrice - penalty;

            // Статус Cancelled — дати одразу звільняються (FindOverlapAsync ігнорує скасовані угоди)
            agreement.Status = AgreementStatus.Cancelled;
            agreement.CancelledAt = DateTime.UtcNow;
            agreement.LockedUntil = null;
            agreement.PenaltyAmount = penalty;
            agreement.RefundAmount = refund;

            await _agreements.UpdateAsync(agreement);
            await PublishAsync(agreement, AgreementEventType.Cancelled, AgreementStatus.Confirmed, currentUserId);

            return new CancellationResultDto
            {
                AgreementId = agreement.Id,
                DaysBeforeCheckIn = daysBefore,
                PaidAmount = agreement.TotalPrice,
                PenaltyAmount = penalty,
                RefundAmount = refund,
                RefundPercent = agreement.TotalPrice == 0 ? 100 : (int)Math.Round(refund / agreement.TotalPrice * 100),
                Policy = policy,
                Status = agreement.Status
            };
        }

        // ---------- Підтвердження ----------
        public async Task<AgreementResponseDto> ConfirmBookingAsync(string agreementId, string confirmedBy = null)
        {
            RentalAgreement agreement = await GetAgreementAsync(agreementId);

            if (agreement.Status != AgreementStatus.PendingApproval)
                throw new ConflictException(
                    $"Підтвердити можна лише угоду у статусі PendingApproval (поточний: {agreement.Status})");

            DateTime now = DateTime.UtcNow;
            if (agreement.LockedUntil.HasValue && agreement.LockedUntil.Value < now)
                throw new ConflictException(
                    $"Термін блокування дат минув {agreement.LockedUntil.Value.ToLocalTime():dd.MM.yyyy HH:mm}, створіть нову заявку");

            RentalAgreement overlap = await _agreements.FindOverlapAsync(agreement.ApartmentId, agreement.CheckIn,
                agreement.CheckOut, now, agreement.Id);
            if (overlap != null)
                throw new ConflictException($"Дати вже зайняті угодою {overlap.Id}");

            agreement.Status = AgreementStatus.Confirmed;
            agreement.ConfirmedAt = now;
            agreement.LockedUntil = null;

            await _agreements.UpdateAsync(agreement);
            await PublishAsync(agreement, AgreementEventType.Confirmed, AgreementStatus.PendingApproval, confirmedBy);
            return _mapper.Map<AgreementResponseDto>(agreement);
        }

        // ---------- ЛР5. Аналітика бронювань (LINQ) ----------
        public async Task<BookingStatisticsDto> GetStatisticsAsync(string apartmentId)
        {
            if (string.IsNullOrWhiteSpace(apartmentId))
                throw new ArgumentException("Id квартири не може бути порожнім", nameof(apartmentId));

            Apartment apartment = await GetApartmentAsync(apartmentId);
            List<RentalAgreement> agreements = await _agreements.GetByApartmentIdAsync(apartment.Id);

            // Нескасовані угоди — для середньої тривалості та найдорожчого бронювання
            List<RentalAgreement> notCancelled = agreements
                .Where(a => a.Status != AgreementStatus.Cancelled)
                .ToList();

            int cancelled = agreements.Count(a => a.Status == AgreementStatus.Cancelled);

            // Дохід: оплачені угоди + штрафи, утримані при скасуванні
            decimal revenue = agreements.Where(IsPaid).Sum(a => a.TotalPrice)
                              + agreements.Where(a => a.Status == AgreementStatus.Cancelled)
                                          .Sum(a => a.PenaltyAmount ?? 0);

            return new BookingStatisticsDto
            {
                ApartmentId = apartment.Id,
                TotalBookings = agreements.Count,
                ActiveBookings = agreements.Count(a => a.Status == AgreementStatus.PendingApproval
                                                    || a.Status == AgreementStatus.Confirmed),
                CancelledBookings = cancelled,
                CancellationRate = agreements.Count == 0 ? 0 : Math.Round(cancelled * 100.0 / agreements.Count, 2),
                AverageNights = notCancelled.Count == 0
                    ? 0
                    : Math.Round(notCancelled.Average(a => (a.CheckOut.Date - a.CheckIn.Date).Days), 2),
                TotalRevenue = revenue,
                MaxBookingPrice = notCancelled.Count == 0 ? 0 : notCancelled.Max(a => a.TotalPrice)
            };
        }

        public async Task<decimal> GetMonthlyRevenueAsync(string apartmentId, int year, int month)
        {
            // Невалідний період відсікається ще до звернення до бази даних
            if (month < 1 || month > 12)
                throw new ArgumentOutOfRangeException(nameof(month), month, "Місяць має бути від 1 до 12");
            if (year < 2000 || year > 2100)
                throw new ArgumentOutOfRangeException(nameof(year), year, "Рік має бути від 2000 до 2100");

            Apartment apartment = await GetApartmentAsync(apartmentId);
            List<RentalAgreement> agreements = await _agreements.GetByApartmentIdAsync(apartment.Id);

            return agreements
                .Where(a => IsPaid(a) && a.CheckIn.Year == year && a.CheckIn.Month == month)
                .Sum(a => a.TotalPrice);
        }

        // Оплаченими вважаються підтверджені та завершені угоди
        private static bool IsPaid(RentalAgreement agreement)
        {
            return agreement.Status == AgreementStatus.Confirmed || agreement.Status == AgreementStatus.Completed;
        }

        // ---------- ЛР9. Observer ----------
        // Сервіс не знає, хто саме підписаний: журнал, сповіщення, статистика чи щось нове
        private Task PublishAsync(RentalAgreement agreement, AgreementEventType type, AgreementStatus? previous, string initiatedBy)
        {
            return _events == null
                ? Task.CompletedTask
                : _events.NotifyAsync(AgreementEvent.From(agreement, type, previous, initiatedBy));
        }

        // ---------- Допоміжні ----------
        private static PriceBreakdown CalculateBreakdown(decimal dailyRate, DateTime checkIn, DateTime checkOut, DateTime now)
        {
            int nights = (checkOut.Date - checkIn.Date).Days;
            decimal basePrice = nights * dailyRate;

            int discountPercent = 0;
            if (nights >= BookingPolicy.MonthDiscountNights)
                discountPercent = BookingPolicy.MonthDiscountPercent;
            else if (nights >= BookingPolicy.WeekDiscountNights)
                discountPercent = BookingPolicy.WeekDiscountPercent;

            decimal discountAmount = Math.Round(basePrice * discountPercent / 100m, 2);
            decimal rentalPrice = basePrice - discountAmount;
            decimal serviceFee = Math.Round(rentalPrice * BookingPolicy.ServiceFeePercent / 100m, 2);

            return new PriceBreakdown
            {
                Nights = nights,
                DailyRate = dailyRate,
                BasePrice = basePrice,
                DiscountPercent = discountPercent,
                DiscountAmount = discountAmount,
                RentalPrice = rentalPrice,
                CleaningFee = BookingPolicy.CleaningFee,
                ServiceFee = serviceFee,
                TotalPrice = rentalPrice + BookingPolicy.CleaningFee + serviceFee,
                CalculatedAt = now
            };
        }

        private static void EnsureValidDates(DateTime checkIn, DateTime checkOut)
        {
            if (checkOut < checkIn.AddDays(1))
                throw new BadRequestException("Дата виїзду має бути пізнішою за дату заїзду щонайменше на 1 добу");
        }

        private static void EnsureOwnerOrAdmin(RentalAgreement agreement, string currentUserId, bool isAdmin)
        {
            if (!isAdmin && agreement.UserId != currentUserId)
                throw new ForbiddenException("Ця угода належить іншому користувачу");
        }

        private async Task<Apartment> GetApartmentAsync(string id)
        {
            return await _apartments.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Квартиру з Id = {id} не знайдено");
        }

        private async Task<RentalAgreement> GetAgreementAsync(string id)
        {
            return await _agreements.GetByIdAsync(id)
                   ?? throw new NotFoundException($"Угоду оренди з Id = {id} не знайдено");
        }
    }
}
