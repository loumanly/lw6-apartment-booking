using System.ComponentModel.DataAnnotations;

namespace LW4.ApartmentBooking.DTOs.Landlords
{
    // Валідація цієї сутності — через DataAnnotations
    public class CreateLandlordDto
    {
        [Required(ErrorMessage = "ПІБ є обов'язковим")]
        [StringLength(100, MinimumLength = 5, ErrorMessage = "ПІБ має містити від 5 до 100 символів")]
        [RegularExpression(@"^[А-ЯІЇЄҐA-Z][а-яіїєґa-z'’\-]+( [А-ЯІЇЄҐA-Z][а-яіїєґa-z'’\-]+){1,2}$",
            ErrorMessage = "ПІБ: 2–3 слова, кожне з великої літери, лише літери")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Телефон є обов'язковим")]
        [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон у форматі +380XXXXXXXXX")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Email є обов'язковим")]
        [StringLength(100, ErrorMessage = "Email не довший за 100 символів")]
        [RegularExpression(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$",
            ErrorMessage = "Email у форматі name@domain.com")]
        public string Email { get; set; }

        [Range(0, 5, ErrorMessage = "Рейтинг має бути від 0 до 5")]
        public double Rating { get; set; }
    }
}
