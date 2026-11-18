using FluentValidation;
using LW4.ApartmentBooking.DTOs.Agreements;

namespace LW4.ApartmentBooking.Validators
{
    // Базові правила для будь-якого DTO угоди
    public abstract class AgreementDtoValidator<T> : AbstractValidator<T> where T : IAgreementDto
    {
        protected AgreementDtoValidator()
        {
            RuleFor(x => x.ApartmentId)
                .NotEmpty().WithMessage("Вкажіть Id квартири")
                .Matches(ValidationPatterns.ObjectId).WithMessage("Id квартири має бути ObjectId (24 hex-символи)");

            RuleFor(x => x.GuestName)
                .NotEmpty().WithMessage("Ім'я гостя є обов'язковим")
                .Length(5, 100).WithMessage("Ім'я гостя має містити від 5 до 100 символів")
                .Matches(ValidationPatterns.PersonName)
                .WithMessage("Ім'я гостя: 2–3 слова, кожне з великої літери, лише літери");

            RuleFor(x => x.GuestPhone)
                .NotEmpty().WithMessage("Телефон гостя є обов'язковим")
                .Matches(ValidationPatterns.Phone).WithMessage("Телефон у форматі +380XXXXXXXXX");

            RuleFor(x => x.CheckIn)
                .NotEmpty().WithMessage("Дата заїзду є обов'язковою");

            RuleFor(x => x.CheckOut)
                .NotEmpty().WithMessage("Дата виїзду є обов'язковою")
                .Must((dto, checkOut) => checkOut.Date >= dto.CheckIn.Date.AddDays(1))
                .WithMessage("Дата виїзду має бути пізнішою за дату заїзду щонайменше на 1 добу");

            RuleFor(x => x.GuestsCount)
                .InclusiveBetween(1, 20).WithMessage("Кількість гостей має бути від 1 до 20");
        }
    }

    public class CreateBookingDtoValidator : AgreementDtoValidator<CreateBookingDto>
    {
        public CreateBookingDtoValidator()
        {
            RuleFor(x => x.CheckIn)
                .Must(d => d.Date >= DateTime.Today).WithMessage("Дата заїзду не може бути в минулому");
        }
    }

    public class CreateAgreementDtoValidator : AgreementDtoValidator<CreateAgreementDto>
    {
        public CreateAgreementDtoValidator()
        {
            RuleFor(x => x.TotalPrice).GreaterThanOrEqualTo(0).WithMessage("Сума не може бути від'ємною");
            RuleFor(x => x.Status).IsInEnum().WithMessage("Невідомий статус");
        }
    }

    public class UpdateAgreementDtoValidator : AgreementDtoValidator<UpdateAgreementDto>
    {
        public UpdateAgreementDtoValidator()
        {
            RuleFor(x => x.TotalPrice).GreaterThanOrEqualTo(0).WithMessage("Сума не може бути від'ємною");
            RuleFor(x => x.Status).IsInEnum().WithMessage("Невідомий статус");
        }
    }
}
