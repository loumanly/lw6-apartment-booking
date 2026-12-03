using System.Text;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using LW4.ApartmentBooking.Services.Export;
using LW5.ApartmentBooking.UnitTests.Helpers;
using Moq;

namespace LW5.ApartmentBooking.UnitTests.Tests
{
    // ЛР7. Factory Method: вибір ConcreteCreator за параметром format і вміст створених документів
    public class AgreementExportServiceTests
    {
        private readonly Mock<IRentalAgreementRepository> _agreementRepo = new Mock<IRentalAgreementRepository>();
        private readonly Mock<IApartmentRepository> _apartmentRepo = new Mock<IApartmentRepository>();
        private readonly AgreementExportService _service;

        public AgreementExportServiceTests()
        {
            var creators = new AgreementDocumentCreator[] { new TextDocumentCreator(), new CsvDocumentCreator(), new HtmlDocumentCreator() };
            _service = new AgreementExportService(_agreementRepo.Object, _apartmentRepo.Object, creators);

            _agreementRepo.Setup(r => r.GetByIdAsync(TestData.AgreementId))
                .ReturnsAsync(TestData.Agreement(AgreementStatus.Confirmed, 20, 3, 5020m));
            _apartmentRepo.Setup(r => r.GetByIdAsync(TestData.ApartmentId)).ReturnsAsync(TestData.Studio());
        }

        [Theory]
        [InlineData("txt", "TextAgreementDocument", "text/plain; charset=utf-8", ".txt")]
        [InlineData("csv", "CsvAgreementDocument", "text/csv; charset=utf-8", ".csv")]
        [InlineData("HTML", "HtmlAgreementDocument", "text/html; charset=utf-8", ".html")]
        public async Task ExportAsync_Format_UsesMatchingCreator(string format, string documentType, string contentType, string extension)
        {
            // Act
            ExportedDocument doc = await _service.ExportAsync(TestData.AgreementId, format, TestData.UserId, isAdmin: false);

            // Assert — фабричний метод відповідного creator'а створив потрібний продукт
            Assert.Equal(documentType, doc.DocumentType);
            Assert.Equal(contentType, doc.ContentType);
            Assert.EndsWith(extension, doc.FileName);
            Assert.NotEmpty(doc.Content);
        }

        [Fact]
        public async Task ExportAsync_NoFormat_UsesDefaultTxt()
        {
            ExportedDocument doc = await _service.ExportAsync(TestData.AgreementId, null, TestData.UserId, false);

            Assert.Equal("txt", doc.Format);
            string text = Encoding.UTF8.GetString(doc.Content);
            Assert.Contains("ДОГОВІР ОРЕНДИ ЖИТЛА", text);
            Assert.Contains("Затишна студія біля Ратуші", text);
        }

        [Fact]
        public async Task ExportAsync_Csv_ContainsTotalAndBom()
        {
            ExportedDocument doc = await _service.ExportAsync(TestData.AgreementId, "csv", TestData.UserId, false);

            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, doc.Content.Take(3).ToArray());
            string csv = Encoding.UTF8.GetString(doc.Content);
            Assert.StartsWith("﻿Поле;Значення", csv);
            Assert.Contains("Разом;5020.00", csv);
        }

        [Fact]
        public async Task ExportAsync_UnknownFormat_ThrowsBadRequest()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.ExportAsync(TestData.AgreementId, "pdf", TestData.UserId, false));

            Assert.Contains("pdf", ex.Message);
            Assert.Contains("txt, csv, html", ex.Message);
            _agreementRepo.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ExportAsync_OtherUsersAgreement_ThrowsForbidden()
        {
            await Assert.ThrowsAsync<ForbiddenException>(
                () => _service.ExportAsync(TestData.AgreementId, "html", TestData.OtherUserId, isAdmin: false));
        }

        [Fact]
        public void GetFormats_ReturnsAllRegisteredCreators()
        {
            var formats = _service.GetFormats().Select(f => f.Format).ToList();

            Assert.Equal(new[] { "txt", "csv", "html" }, formats);
        }
    }
}
