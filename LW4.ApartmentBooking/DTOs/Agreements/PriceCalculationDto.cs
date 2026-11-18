namespace LW4.ApartmentBooking.DTOs.Agreements
{
    // Відповідь бізнес-задачі 2 «Розрахунок вартості та знижок»
    public class PriceCalculationDto
    {
        public int Nights { get; set; }
        public decimal DailyRate { get; set; }
        public decimal BasePrice { get; set; }
        public int DiscountPercent { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal RentalPrice { get; set; }
        public decimal CleaningFee { get; set; }
        public decimal ServiceFee { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime CalculatedAt { get; set; }
    }
}
