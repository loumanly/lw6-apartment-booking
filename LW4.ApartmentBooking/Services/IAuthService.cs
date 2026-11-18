using LW4.ApartmentBooking.DTOs.Auth;

namespace LW4.ApartmentBooking.Services
{
    public interface IAuthService
    {
        Task<UserResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
        Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto);
        Task<UserResponseDto> GetCurrentUserAsync(string userId);
    }
}
