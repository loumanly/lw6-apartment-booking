using AutoMapper;
using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services;
using LW5.ApartmentBooking.UnitTests.Helpers;
using Moq;

namespace LW5.ApartmentBooking.UnitTests.Tests
{
    // Юніт-тести бізнес-задач BookingService (варіант 1 «Бронювання житла»).
    // Репозиторії замінено mock-об'єктами — MongoDB у цих тестах не використовується.
    public class BookingServiceTests
    {
        private readonly Mock<IApartmentRepository> _apartmentRepo = new Mock<IApartmentRepository>();
        private readonly Mock<IRentalAgreementRepository> _agreementRepo = new Mock<IRentalAgreementRepository>();
        private readonly IMapper _mapper = TestData.CreateMapper();
        private readonly BookingService _service;

        public BookingServiceTests()
        {
            _service = new BookingService(_apartmentRepo.Object, _agreementRepo.Object, _mapper);
        }

        private CreateBookingDto Booking(int checkInInDays, int nights, int guests = 2)
        {
            return new CreateBookingDto
            {
                ApartmentId = TestData.ApartmentId,
                GuestName = "Максим Бондаренко",
                GuestPhone = "+380661234567",
                CheckIn = DateTime.Today.AddDays(checkInInDays),
                CheckOut = DateTime.Today.AddDays(checkInInDays + nights),
                GuestsCount = guests
            };
        }

        // ================= Бізнес-задача 2. Розрахунок вартості =================

        [Fact]
        public async Task GetPriceQuoteAsync_ThreeNights_ReturnsPriceWithoutDiscount()
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
            DateTime checkIn = DateTime.Today.AddDays(10);

            // Act
            PriceCalculationDto price = await _service.GetPriceQuoteAsync(TestData.ApartmentId, checkIn, checkIn.AddDays(3));

            // Assert — 3 × 1400 = 4200; сервісний збір 10 % = 420; прибирання 400
            Assert.Equal(3, price.Nights);
            Assert.Equal(4200m, price.BasePrice);
            Assert.Equal(0, price.DiscountPercent);
            Assert.Equal(420m, price.ServiceFee);
            Assert.Equal(400m, price.CleaningFee);
            Assert.Equal(5000m, price.TotalPrice); // ЛР6: навмисно зламаний тест (перевірка CI)
            _apartmentRepo.Verify(r => r.GetByIdAsync(TestData.ApartmentId), Times.Once);
        }

        [Theory]
        [InlineData(6, 0)]     // межа: ще без знижки
        [InlineData(7, 10)]    // межа: тижнева знижка
        [InlineData(29, 10)]
        [InlineData(30, 20)]   // межа: місячна знижка
        public async Task GetPriceQuoteAsync_DifferentStayLength_AppliesExpectedDiscount(int nights, int expectedDiscount)
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
            DateTime checkIn = DateTime.Today.AddDays(5);

            // Act
            PriceCalculationDto price = await _service.GetPriceQuoteAsync(TestData.ApartmentId, checkIn, checkIn.AddDays(nights));

            // Assert
            Assert.Equal(expectedDiscount, price.DiscountPercent);
            Assert.Equal(price.BasePrice * expectedDiscount / 100m, price.DiscountAmount);
            Assert.Equal(price.RentalPrice + price.CleaningFee + price.ServiceFee, price.TotalPrice);
        }

        [Fact]
        public async Task GetPriceQuoteAsync_CheckOutEqualsCheckIn_ThrowsBadRequestException()
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
            DateTime day = DateTime.Today.AddDays(3);

            // Act & Assert — гранична умова: 0 ночей
            await Assert.ThrowsAsync<BadRequestException>(() => _service.GetPriceQuoteAsync(TestData.ApartmentId, day, day));
        }

        [Fact]
        public async Task GetPriceQuoteAsync_ApartmentNotFound_ThrowsNotFoundException()
        {
            // Arrange — репозиторій повертає null
            _apartmentRepo.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((Apartment)null);

            // Act
            NotFoundException ex = await Assert.ThrowsAsync<NotFoundException>(() =>
                _service.GetPriceQuoteAsync("000000000000000000000000", DateTime.Today, DateTime.Today.AddDays(2)));

            // Assert
            Assert.Contains("не знайдено", ex.Message);
            _apartmentRepo.Verify(r => r.GetByIdAsync("000000000000000000000000"), Times.Once);
        }

        // ================= Бізнес-задача 1. Створення бронювання =================

        [Fact]
        public async Task CreateBookingAsync_ValidRequest_SavesPendingAgreementWithLock()
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
            _agreementRepo.Setup(r => r.FindOverlapAsync(TestData.ApartmentId, It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync((RentalAgreement)null);

            // Act
            AgreementResponseDto result = await _service.CreateBookingAsync(Booking(40, 3), TestData.UserId);

            // Assert
            Assert.Equal(AgreementStatus.PendingApproval, result.Status);
            Assert.Equal(3, result.Nights);
            Assert.Equal(5020m, result.TotalPrice);
            Assert.Equal(TestData.UserId, result.UserId);
            Assert.NotNull(result.LockedUntil);
            Assert.InRange(result.LockedUntil.Value, DateTime.UtcNow.AddHours(23.9), DateTime.UtcNow.AddHours(24));

            _agreementRepo.Verify(r => r.CreateAsync(It.Is<RentalAgreement>(a =>
                a.Status == AgreementStatus.PendingApproval &&
                a.ApartmentId == TestData.ApartmentId &&
                a.TotalPrice == 5020m)), Times.Once);
        }

        [Fact]
        public async Task CreateBookingAsync_ApartmentUnavailable_ThrowsConflictAndDoesNotSave()
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio(isAvailable: false));

            // Act & Assert
            await Assert.ThrowsAsync<ConflictException>(() => _service.CreateBookingAsync(Booking(40, 3), TestData.UserId));
            _agreementRepo.Verify(r => r.CreateAsync(It.IsAny<RentalAgreement>()), Times.Never);
        }

        [Fact]
        public async Task CreateBookingAsync_TooManyGuests_ThrowsConflictException()
        {
            // Arrange — студія розрахована на 2 гостей
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());

            // Act
            ConflictException ex = await Assert.ThrowsAsync<ConflictException>(() =>
                _service.CreateBookingAsync(Booking(40, 3, guests: 5), TestData.UserId));

            // Assert
            Assert.Contains("перевищує", ex.Message);
            _agreementRepo.Verify(r => r.CreateAsync(It.IsAny<RentalAgreement>()), Times.Never);
        }

        [Fact]
        public async Task CreateBookingAsync_DatesOverlap_ThrowsConflictException()
        {
            // Arrange — у репозиторії вже є угода на ці дати
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
            _agreementRepo.Setup(r => r.FindOverlapAsync(It.IsAny<string>(), It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.Confirmed, 40, 3, 5020m));

            // Act & Assert
            await Assert.ThrowsAsync<ConflictException>(() => _service.CreateBookingAsync(Booking(41, 2), TestData.UserId));
            _agreementRepo.Verify(r => r.FindOverlapAsync(TestData.ApartmentId, It.IsAny<DateTime>(),
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), null), Times.Once);
            _agreementRepo.Verify(r => r.CreateAsync(It.IsAny<RentalAgreement>()), Times.Never);
        }

        [Fact]
        public async Task CreateBookingAsync_CheckInInPast_ThrowsBadRequestException()
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());

            // Act & Assert
            await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateBookingAsync(Booking(-2, 3), TestData.UserId));
        }

        // ================= Бізнес-задача 3. Скасування =================

        [Fact]
        public async Task CancelBookingAsync_MoreThan7DaysBefore_RefundsFullPrice()
        {
            // Arrange
            RentalAgreement agreement = TestData.Agreement(AgreementStatus.Confirmed, 20, 3, 5020m);
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId)).ReturnsAsync(agreement);

            // Act
            CancellationResultDto result = await _service.CancelBookingAsync(TestData.AgreementId, TestData.UserId, false);

            // Assert
            Assert.Equal(0m, result.PenaltyAmount);
            Assert.Equal(5020m, result.RefundAmount);
            Assert.Equal(100, result.RefundPercent);
            Assert.Equal(AgreementStatus.Cancelled, result.Status);
            Assert.StartsWith("До заїзду 7+", result.Policy);
            _agreementRepo.Verify(r => r.UpdateAsync(It.Is<RentalAgreement>(a =>
                a.Status == AgreementStatus.Cancelled && a.CancelledAt != null)), Times.Once);
        }

        [Fact]
        public async Task CancelBookingAsync_LessThan7DaysBefore_KeepsPenaltyForTwoNights()
        {
            // Arrange — 7 ночей, 10 102 грн, заїзд через 3 доби
            RentalAgreement agreement = TestData.Agreement(AgreementStatus.Confirmed, 3, 7, 10102m);
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId)).ReturnsAsync(agreement);

            // Act
            CancellationResultDto result = await _service.CancelBookingAsync(TestData.AgreementId, TestData.UserId, false);

            // Assert — штраф = 2 × 1400 = 2800
            Assert.Equal(2800m, result.PenaltyAmount);
            Assert.Equal(7302m, result.RefundAmount);
            Assert.Equal(72, result.RefundPercent);
            Assert.Equal(3, result.DaysBeforeCheckIn);
        }

        [Theory]
        [InlineData(AgreementStatus.PendingApproval)]
        [InlineData(AgreementStatus.Cancelled)]
        [InlineData(AgreementStatus.Completed)]
        public async Task CancelBookingAsync_StatusNotConfirmed_ThrowsConflictAndDoesNotUpdate(AgreementStatus status)
        {
            // Arrange
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(status, 20, 3, 5020m));

            // Act & Assert
            await Assert.ThrowsAsync<ConflictException>(() =>
                _service.CancelBookingAsync(TestData.AgreementId, TestData.UserId, false));
            _agreementRepo.Verify(r => r.UpdateAsync(It.IsAny<RentalAgreement>()), Times.Never);
        }

        [Fact]
        public async Task CancelBookingAsync_AgreementOfAnotherUser_ThrowsForbiddenException()
        {
            // Arrange
            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.Confirmed, 20, 3, 5020m, TestData.OtherUserId));

            // Act & Assert
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _service.CancelBookingAsync(TestData.AgreementId, TestData.UserId, isAdmin: false));
        }
    }
}
