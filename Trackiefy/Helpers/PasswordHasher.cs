using System.Security.Cryptography;
using System.Text;

namespace Trackiefy.Helpers
{
    /// <summary>
    /// Utility class for password hashing using SHA-256.
    /// Used for login verification against the PasswordHash stored in SQL Server.
    /// 
    /// NOTE: SHA-256 is used here for academic demonstration and simplicity.
    /// In production, use bcrypt/scrypt/Argon2 via a library like BCrypt.Net.
    /// </summary>
    public static class PasswordHasher
    {
        /// <summary>
        /// Computes the SHA-256 hash of the given plaintext password,
        /// returning the result as a lowercase hex string.
        /// </summary>
        public static string ComputeHash(string plainText)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainText));
            StringBuilder sb = new(64);
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Verifies a plaintext password against a stored hash.
        /// </summary>
        public static bool VerifyHash(string plainText, string storedHash)
        {
            string computedHash = ComputeHash(plainText);
            return string.Equals(computedHash, storedHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}
