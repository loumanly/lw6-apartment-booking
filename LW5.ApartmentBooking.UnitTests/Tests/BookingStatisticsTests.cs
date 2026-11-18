using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services;
using LW5.ApartmentBooking.UnitTests.Helpers;
using Moq;

namespace LW5.ApartmentBooking.UnitTests.Tests
{
    // Юніт-тести нових методів аналітики BookingService (агрегація LINQ над колекцією угод)
    public class BookingStatisticsTests
    {
        private readonly Mock<IApartmentRepository> _apartmentRepo = new Mock<IApartmentRepository>();
        private readonly Mock<IRentalAgreementRepository> _agreementRepo = new Mock<IRentalAgreementRepository>();
        private readonly BookingService _service;

        public BookingStatisticsTests()
        {
            _service = new BookingService(_apartmentRepo.Object, _agreementRepo.Object, TestData.CreateMapper());
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
        }

        private static RentalAgreement At(AgreementStatus status, DateTime checkIn, int nights, decimal total,
            decimal? penalty = null)
        {
            return new RentalAgreement
            {
                ApartmentId = TestData.ApartmentId,
                CheckIn = checkIn,
                CheckOut = checkIn.AddDays(nights),
                TotalPrice = total,
                Status = status,
                PenaltyAmount = penalty
            };
        }

        // 4 угоди: Confirmed (3 ночі), Completed (7), Cancelled зі штрафом (4), PendingApproval (2)
        private static List<RentalAgreement> SampleAgreements()
        {
            return new List<RentalAgreement>
            {
                At(AgreementStatus.Confirmed, new DateTime(2026, 11, 5), 3, 5020m),
                At(AgreementStatus.Completed, new DateTime(2026, 11, 20), 7, 10102m),
                At(AgreementStatus.Cancelled, new DateTime(2026, 11, 10), 4, 6000m, penalty: 2800m),
                At(AgreementStatus.PendingApproval, new DateTime(2026, 12, 1), 2, 3480m)
            };
        }

        [Fact]
        public async Task GetStatisticsAsync_SeveralAgreements_ReturnsCorrectAggregates()
        {
            // Arrange — мокаємо метод, що повертає колекцію
            _agreementRepo.Setup(r => r.GetByApartmentIdAsync(TestData.ApartmentId)).ReturnsAsync(SampleAgreements());

            // Act
            BookingStatisticsDto stats = await _service.GetStatisticsAsync(TestData.ApartmentId);

            // Assert
            Assert.Equal(4, stats.TotalBookings);
            Assert.Equal(2, stats.ActiveBookings);
            Assert.Equal(1, stats.CancelledBookings);
            Assert.Equal(25.0, stats.CancellationRate);
            Assert.Equal(4.0, stats.AverageNights);           // (3 + 7 + 2) / 3, скасована не враховується
            Assert.Equal(17922m, stats.TotalRevenue);          // 5020 + 10102 + штраф 2800
            Assert.Equal(10102m, stats.MaxBookingPrice);
            Assert.InRange(stats.CancellationRate, 0, 100);
        }

        [Fact]
        public async Task GetStatisticsAsync_NoAgreements_ReturnsZeros()
        {
            // Arrange — порожня колекція (гранична умова: Average/Max на порожньому списку)
            _agreementRepo.Setup(r => r.GetByApartmentIdAsync(TestData.ApartmentId)).ReturnsAsync(new List<RentalAgreement>());

            // Act
            BookingStatisticsDto stats = await _service.GetStatisticsAsync(TestData.ApartmentId);

            // Assert
            Assert.Equal(0, stats.TotalBookings);
            Assert.Equal(0, stats.AverageNights);
            Assert.Equal(0m, stats.TotalRevenue);
            Assert.Equal(0m, stats.MaxBookingPrice);
            Assert.Equal(0, stats.CancellationRate);
        }

        [Fact]
        public async Task GetStatisticsAsync_OnlyCancelledAgreements_AverageAndMaxAreZero()
        {
            // Arrange
            _agreementRepo.Setup(r => r.GetByApartmentIdAsync(TestData.ApartmentId)).ReturnsAsync(new List<RentalAgreement>
            {
                At(AgreementStatus.Cancelled, new DateTime(2026, 11, 1), 3, 5020m),
                At(AgreementStatus.Cancelled, new DateTime(2026, 11, 8), 2, 3480m, penalty: 2800m)
            });

            // Act
            BookingStatisticsDto stats = await _service.GetStatisticsAsync(TestData.ApartmentId);

            // Assert
            Assert.Equal(100.0, stats.CancellationRate);
            Assert.Equal(0, stats.AverageNights);
            Assert.Equal(2800m, stats.TotalRevenue);    // лише утриманий штраф
            Assert.Equal(0, stats.ActiveBookings);
        }

        [Fact]
        public async Task GetStatisticsAsync_ApartmentNotFound_ThrowsAndDoesNotReadAgreements()
        {
            // Arrange
            _apartmentRepo.Setup(r => r.GetByIdAsync("6718a1f2c3d4e5f6a7b8c999")).ReturnsAsync((Apartment)null);

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetStatisticsAsync("6718a1f2c3d4e5f6a7b8c999"));
            _agreementRepo.Verify(r => r.GetByApartmentIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetStatisticsAsync_EmptyId_ThrowsArgumentException(string id)
        {
            // Act & Assert
            ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.GetStatisticsAsync(id));
            Assert.Equal("apartmentId", ex.ParamName);
            _apartmentRepo.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(2026, 11, 15122)]   // 5020 + 10102; скасована угода не враховується
        [InlineData(2026, 12, 0)]       // у грудні лише PendingApproval — ще не оплачено
        [InlineData(2027, 1, 0)]        // місяць без угод
        public async Task GetMonthlyRevenueAsync_ReturnsSumOfPaidAgreements(int year, int month, int expected)
        {
            // Arrange
            _agreementRepo.Setup(r => r.GetByApartmentIdAsync(TestData.ApartmentId)).ReturnsAsync(SampleAgreements());

            // Act
            decimal revenue = await _service.GetMonthlyRevenueAsync(TestData.ApartmentId, year, month);

            // Assert
            Assert.Equal(expected, revenue);
            _agreementRepo.Verify(r => r.GetByApartmentIdAsync(TestData.ApartmentId), Times.Once);
        }

        [Theory]
        [InlineData(2026, 0)]
        [InlineData(2026, 13)]
        [InlineData(1999, 5)]
        public async Task GetMonthlyRevenueAsync_InvalidPeriod_ThrowsArgumentOutOfRangeException(int year, int month)
        {
            // Act & Assert
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                _service.GetMonthlyRevenueAsync(TestData.ApartmentId, year, month));

            // Невалідні аргументи відсікаються до звернення до репозиторіїв
            _apartmentRepo.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
            _agreementRepo.VerifyNoOtherCalls();
        }
    }
}
