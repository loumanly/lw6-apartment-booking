using FluentValidation;
using LW4.ApartmentBooking.DTOs.Apartments;

namespace LW4.ApartmentBooking.Validators
{
    // Правила з LW3, тепер для DTO (FluentValidation + Regex)
    public abstract class ApartmentDtoValidator<T> : AbstractValidator<T> where T : IApartmentDto
    {
        protected ApartmentDtoValidator()
        {
            RuleFor(x => x.LandlordId)
                .NotEmpty().WithMessage("Вкажіть Id орендодавця")
                .Matches(ValidationPatterns.ObjectId).WithMessage("Id орендодавця має бути ObjectId (24 hex-символи)");

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Назва є обов'язковою")
                .Length(5, 150).WithMessage("Назва має містити від 5 до 150 символів")
                .Matches(@"^[\p{L}0-9 .,""'’«»\-!]+$").WithMessage("Назва містить недопустимі символи");

            RuleFor(x => x.City)
                .NotEmpty().WithMessage("Місто є обов'язковим")
                .Matches(@"^[А-ЯІЇЄҐA-Z][а-яіїєґa-z'’]+([ \-][А-ЯІЇЄҐA-Z]?[а-яіїєґa-z'’]+)*$")
                .WithMessage("Місто: з великої літери, лише літери, пробіл або дефіс");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Адреса є обов'язковою")
                .Matches(@"^(вул\.|просп\.|пров\.|бульв\.|пл\.) [\p{L}0-9 .'’\-]+, \d+[А-Яа-яA-Za-z]?(/\d+)?$")
                .WithMessage("Адреса у форматі: вул. Назва, 12 (або просп./пров./бульв./пл.)");

            RuleFor(x => x.Type)
                .IsInEnum().WithMessage("Невідомий тип житла");

            RuleFor(x => x.DailyRate)
                .InclusiveBetween(100, 100000).WithMessage("Ціна за добу має бути від 100 до 100000 грн")
                .PrecisionScale(8, 2, true).WithMessage("Ціна — не більше 2 знаків після коми");

            RuleFor(x => x.MaxGuests)
                .InclusiveBetween(1, 20).WithMessage("Кількість гостей має бути від 1 до 20");
        }
    }

    public class CreateApartmentDtoValidator : ApartmentDtoValidator<CreateApartmentDto>
    {
    }

    public class UpdateApartmentDtoValidator : ApartmentDtoValidator<UpdateApartmentDto>
    {
    }
}
