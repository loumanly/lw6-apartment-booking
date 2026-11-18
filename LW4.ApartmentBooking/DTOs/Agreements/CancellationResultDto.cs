using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.DTOs.Agreements
{
    // Відповідь бізнес-задачі 3 «Скасування та політика повернення»
    public class CancellationResultDto
    {
        public string AgreementId { get; set; }
        public int DaysBeforeCheckIn { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public decimal RefundAmount { get; set; }
        public int RefundPercent { get; set; }
        public string Policy { get; set; }
        public AgreementStatus Status { get; set; }
    }
}
