using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.DTOs.Agreements
{
    // Адміністративний CRUD угоди (без бізнес-правил бронювання)
    public class CreateAgreementDto : IAgreementDto
    {
        public string ApartmentId { get; set; }
        public string GuestName { get; set; }
        public string GuestPhone { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int GuestsCount { get; set; }
        public decimal TotalPrice { get; set; }
        public AgreementStatus Status { get; set; } = AgreementStatus.PendingApproval;
    }
}
