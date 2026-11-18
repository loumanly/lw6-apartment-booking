namespace LW4.ApartmentBooking.Models
{
    public enum ApartmentType
    {
        Studio,
        OneRoom,
        TwoRoom,
        ThreeRoom,
        House
    }

    public enum AgreementStatus
    {
        PendingApproval,
        Confirmed,
        Cancelled,
        Completed
    }

    public enum UserRole
    {
        User,
        Admin
    }
}
