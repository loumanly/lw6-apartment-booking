using FluentValidation;
using LW4.ApartmentBooking.DTOs.Auth;

namespace LW4.ApartmentBooking.Validators
{
    public class RegisterDtoValidator : AbstractValidator<RegisterDto>
    {
        public RegisterDtoValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email є обов'язковим")
                .MaximumLength(100).WithMessage("Email не довший за 100 символів")
                .Matches(ValidationPatterns.Email).WithMessage("Email у форматі name@domain.com");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Пароль є обов'язковим")
                .Matches(ValidationPatterns.Password)
                .WithMessage("Пароль: 8–64 символи, мінімум одна велика, одна мала літера та одна цифра");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("ПІБ є обов'язковим")
                .Matches(ValidationPatterns.PersonName)
                .WithMessage("ПІБ: 2–3 слова, кожне з великої літери, лише літери");
        }
    }

    public class LoginDtoValidator : AbstractValidator<LoginDto>
    {
        public LoginDtoValidator()
        {
            RuleFor(x => x.Email).NotEmpty().WithMessage("Email є обов'язковим");
            RuleFor(x => x.Password).NotEmpty().WithMessage("Пароль є обов'язковим");
        }
    }

    public class RefreshTokenDtoValidator : AbstractValidator<RefreshTokenDto>
    {
        public RefreshTokenDtoValidator()
        {
            RuleFor(x => x.AccessToken).NotEmpty().WithMessage("Access token є обов'язковим");
            RuleFor(x => x.RefreshToken).NotEmpty().WithMessage("Refresh token є обов'язковим");
        }
    }
}
