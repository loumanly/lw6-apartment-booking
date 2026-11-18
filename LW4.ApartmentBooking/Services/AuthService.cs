using System.Security.Claims;
using AutoMapper;
using LW4.ApartmentBooking.DTOs.Auth;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Repositories;
using Microsoft.AspNetCore.Identity;

namespace LW4.ApartmentBooking.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _users;
        private readonly ITokenService _tokens;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IMapper _mapper;

        public AuthService(IUserRepository users, ITokenService tokens, IPasswordHasher<User> passwordHasher, IMapper mapper)
        {
            _users = users;
            _tokens = tokens;
            _passwordHasher = passwordHasher;
            _mapper = mapper;
        }

        public async Task<UserResponseDto> RegisterAsync(RegisterDto dto)
        {
            string email = dto.Email.Trim().ToLowerInvariant();
            if (await _users.GetByEmailAsync(email) != null)
                throw new ConflictException($"Користувач з email {email} вже зареєстрований");

            var user = new User
            {
                Email = email,
                FullName = dto.FullName.Trim(),
                Role = UserRole.User,          // реєстрація завжди дає роль User
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

            await _users.CreateAsync(user);
            return _mapper.Map<UserResponseDto>(user);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            User user = await _users.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());

            if (user == null ||
                _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
                throw new UnauthorizedException("Невірний email або пароль");

            return await IssueTokensAsync(user);
        }

        public async Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto)
        {
            ClaimsIdentity identity = await _tokens.GetIdentityFromExpiredTokenAsync(dto.AccessToken);
            string userId = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            User user = await _users.GetByIdAsync(userId);

            // refresh token має належати саме цьому користувачу
            if (user == null || user.RefreshTokenHash == null || user.RefreshTokenHash != _tokens.HashToken(dto.RefreshToken))
                throw new UnauthorizedException("Refresh token недійсний");

            if (user.RefreshTokenExpiresAt == null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
                throw new UnauthorizedException("Термін дії refresh token минув, увійдіть повторно");

            // старий refresh token замінюється новим (одноразове використання)
            return await IssueTokensAsync(user);
        }

        public async Task<UserResponseDto> GetCurrentUserAsync(string userId)
        {
            User user = await _users.GetByIdAsync(userId)
                        ?? throw new NotFoundException("Користувача не знайдено");
            return _mapper.Map<UserResponseDto>(user);
        }

        private async Task<AuthResponseDto> IssueTokensAsync(User user)
        {
            (string accessToken, DateTime accessExpires) = _tokens.CreateAccessToken(user);
            (string refreshToken, DateTime refreshExpires) = _tokens.CreateRefreshToken();

            user.RefreshTokenHash = _tokens.HashToken(refreshToken);
            user.RefreshTokenExpiresAt = refreshExpires;
            await _users.UpdateAsync(user);

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessExpires,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshExpires,
                User = _mapper.Map<UserResponseDto>(user)
            };
        }
    }
}
