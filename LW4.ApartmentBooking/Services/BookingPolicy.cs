namespace LW4.ApartmentBooking.Services
{
    // Константи правил варіанту 1 «Бронювання житла»
    public static class BookingPolicy
    {
        public const int LockHours = 24;              // тимчасове блокування дат для розгляду власником
        public const int WeekDiscountNights = 7;
        public const int WeekDiscountPercent = 10;
        public const int MonthDiscountNights = 30;
        public const int MonthDiscountPercent = 20;
        public const decimal CleaningFee = 400m;      // фіксований збір за прибирання, грн
        public const decimal ServiceFeePercent = 10m; // сервісний збір платформи
        public const int FreeCancellationDays = 7;    // 7+ діб до заїзду — повернення 100%
        public const int PenaltyNights = 2;           // інакше штраф = вартість перших 2 діб
    }
}
