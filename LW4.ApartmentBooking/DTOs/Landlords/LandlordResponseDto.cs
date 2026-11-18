namespace LW4.ApartmentBooking.DTOs.Landlords
{
    public class LandlordResponseDto
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public double Rating { get; set; }
        public DateTime RegisteredAt { get; set; }
    }
}
