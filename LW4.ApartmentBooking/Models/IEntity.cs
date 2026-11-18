namespace LW4.ApartmentBooking.Models
{
    // Спільний контракт для документів MongoDB: кожен має рядковий Id (ObjectId)
    public interface IEntity
    {
        string Id { get; set; }
    }
}
