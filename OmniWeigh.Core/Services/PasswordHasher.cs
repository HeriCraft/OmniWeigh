using System;
using System.Security.Cryptography;

namespace OmniWeigh.Core.Services
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000; // PBKDF2 iterations

        public static (string Hash, string Salt) HashPassword(string password)
        {
            byte[] salt;
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt = new byte[SaltSize]);
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(HashSize);
                return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
            }
        }

        public static (string Hash, string Salt) HashPasswordWithSalt(string password, string base64Salt)
        {
            byte[] salt = Convert.FromBase64String(base64Salt);
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(HashSize);
                return (Convert.ToBase64String(hash), base64Salt);
            }
        }

        public static bool VerifyPassword(string password, string hashedPassword, string saltBase64)
        {
            try
            {
                byte[] hashBytes = Convert.FromBase64String(hashedPassword);
                byte[] salt = Convert.FromBase64String(saltBase64);

                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                {
                    byte[] hash = pbkdf2.GetBytes(HashSize);

                    if (hashBytes.Length != hash.Length) return false;

                    for (int i = 0; i < HashSize; i++)
                    {
                        if (hashBytes[i] != hash[i])
                        {
                            return false;
                        }
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
