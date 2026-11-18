namespace LW4.ApartmentBooking.DTOs.Auth
{
    // Access token (можна прострочений) потрібен, щоб перевірити, кому належить refresh token
    public class RefreshTokenDto
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
    }
}
