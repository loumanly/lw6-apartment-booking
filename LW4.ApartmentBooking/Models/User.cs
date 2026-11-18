using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LW4.ApartmentBooking.Models
{
    public class User : IEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        public string Email { get; set; }
        public string FullName { get; set; }

        // Пароль зберігається лише як хеш (PBKDF2 через PasswordHasher)
        public string PasswordHash { get; set; }

        public UserRole Role { get; set; } = UserRole.User;

        // Refresh token зберігається як SHA-256 хеш разом із терміном дії
        public string RefreshTokenHash { get; set; }
        public DateTime? RefreshTokenExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
