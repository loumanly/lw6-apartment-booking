using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.DTOs.Auth
{
    public class UserResponseDto
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public UserRole Role { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
