using System.Security.Cryptography;
using System.Text;

namespace PharmacyWarehouse.BusinessLogic.Services
{
    /// <summary>Хеширование паролей SHA-256 с солью (раздел 5.1 методички).</summary>
    public static class PasswordHasher
    {
        public static (string Hash, string Salt) CreateHash(string password)
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
            string salt = Convert.ToBase64String(saltBytes);
            string hash = ComputeHash(password, saltBytes);
            return (hash, salt);
        }

        public static bool Verify(string password, string storedHash, string storedSalt)
        {
            byte[] saltBytes = Convert.FromBase64String(storedSalt);
            string computed = ComputeHash(password, saltBytes);
            return computed == storedHash;
        }

        private static string ComputeHash(string password, byte[] salt)
        {
            using var sha = SHA256.Create();
            byte[] combined = Encoding.UTF8.GetBytes(password)
                .Concat(salt).ToArray();
            byte[] hashBytes = sha.ComputeHash(combined);
            return Convert.ToBase64String(hashBytes);
        }
    }
}
