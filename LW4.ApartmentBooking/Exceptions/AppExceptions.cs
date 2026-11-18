namespace LW4.ApartmentBooking.Exceptions
{
    // Єдиний підхід до помилок: сервіс кидає бізнес-виняток із повідомленням про порушене правило,
    // GlobalExceptionHandler перетворює його на HTTP-відповідь з потрібним кодом.
    public abstract class AppException : Exception
    {
        public int StatusCode { get; }
        public string Title { get; }

        protected AppException(string message, int statusCode, string title) : base(message)
        {
            StatusCode = statusCode;
            Title = title;
        }
    }

    public class BadRequestException : AppException
    {
        public BadRequestException(string message)
            : base(message, StatusCodes.Status400BadRequest, "Некоректні дані") { }
    }

    public class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message)
            : base(message, StatusCodes.Status401Unauthorized, "Помилка автентифікації") { }
    }

    public class ForbiddenException : AppException
    {
        public ForbiddenException(string message)
            : base(message, StatusCodes.Status403Forbidden, "Доступ заборонено") { }
    }

    public class NotFoundException : AppException
    {
        public NotFoundException(string message)
            : base(message, StatusCodes.Status404NotFound, "Не знайдено") { }
    }

    public class ConflictException : AppException
    {
        public ConflictException(string message)
            : base(message, StatusCodes.Status409Conflict, "Конфлікт зі станом або правилом") { }
    }
}
