namespace LW4.ApartmentBooking.Validators
{
    // Регулярні вирази, спільні для кількох валідаторів
    public static class ValidationPatterns
    {
        public const string ObjectId = @"^[0-9a-fA-F]{24}$";
        public const string PersonName = @"^[А-ЯІЇЄҐA-Z][а-яіїєґa-z'’\-]+( [А-ЯІЇЄҐA-Z][а-яіїєґa-z'’\-]+){1,2}$";
        public const string Phone = @"^\+380\d{9}$";
        public const string Email = @"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$";
        public const string Password = @"^(?=.*[a-zа-яіїєґ])(?=.*[A-ZА-ЯІЇЄҐ])(?=.*\d).{8,64}$";
    }
}
