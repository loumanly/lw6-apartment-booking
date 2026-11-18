using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LW4.ApartmentBooking.Exceptions;
using LW4.ApartmentBooking.Models;
using LW4.ApartmentBooking.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LW4.ApartmentBooking.Services
{
    public class TokenService : ITokenService
    {
        private readonly JwtSettings _settings;

        public TokenService(IOptions<JwtSettings> settings)
        {
            _settings = settings.Value;
        }

        // Ті самі параметри використовує JwtBearer у Program.cs
        public static TokenValidationParameters CreateValidationParameters(JwtSettings settings, bool validateLifetime)
        {
            return new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                ValidateIssuer = true,
                ValidIssuer = settings.Issuer,
                ValidateAudience = true,
                ValidAudience = settings.Audience,
                ValidateLifetime = validateLifetime,
                ClockSkew = TimeSpan.Zero,                 // прострочений токен відхиляється одразу
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };
        }

        public (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
        {
            DateTime now = DateTime.UtcNow;
            DateTime expires = now.AddMinutes(_settings.AccessTokenMinutes);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = _settings.Issuer,
                Audience = _settings.Audience,
                IssuedAt = now,
                NotBefore = now,
                Expires = expires,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)),
                    SecurityAlgorithms.HmacSha256)
            };

            return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
        }

        public (string Token, DateTime ExpiresAt) CreateRefreshToken()
        {
            string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            return (token, DateTime.UtcNow.AddDays(_settings.RefreshTokenDays));
        }

        public string HashToken(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }

        public async Task<ClaimsIdentity> GetIdentityFromExpiredTokenAsync(string accessToken)
        {
            TokenValidationResult result = await new JsonWebTokenHandler()
                .ValidateTokenAsync(accessToken, CreateValidationParameters(_settings, validateLifetime: false));

            if (!result.IsValid)
                throw new UnauthorizedException("Некоректний access token");

            return result.ClaimsIdentity;
        }
    }
}
