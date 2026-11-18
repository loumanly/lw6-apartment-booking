namespace LW4.ApartmentBooking.DTOs.Agreements
{
    // ЛР5. Аналітика бронювань однієї квартири (агрегація LINQ у BookingService)
    public class BookingStatisticsDto
    {
        public string ApartmentId { get; set; }
        public int TotalBookings { get; set; }
        public int ActiveBookings { get; set; }       // PendingApproval + Confirmed
        public int CancelledBookings { get; set; }
        public double CancellationRate { get; set; }  // частка скасованих, %
        public double AverageNights { get; set; }     // середня тривалість проживання (без скасованих)
        public decimal TotalRevenue { get; set; }     // Confirmed + Completed + утримані штрафи
        public decimal MaxBookingPrice { get; set; }  // найдорожча нескасована угода
    }
}
