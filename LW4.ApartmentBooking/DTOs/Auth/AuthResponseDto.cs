namespace LW4.ApartmentBooking.DTOs.Auth
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; }
        public DateTime AccessTokenExpiresAt { get; set; }
        public string RefreshToken { get; set; }
        public DateTime RefreshTokenExpiresAt { get; set; }
        public UserResponseDto User { get; set; }
    }
}
