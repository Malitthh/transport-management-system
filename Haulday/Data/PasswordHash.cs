using System;
using System.Linq;
using System.Security.Cryptography;

namespace Haulday.Data
{
    /// <summary>What is saved instead of a password: "salt:hash". It can check one and cannot give it back.</summary>
    internal static class PasswordHash
    {
        private const int Iterations = 100000;

        public static string Create(string password)
        {
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);
            return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(Derive(password, salt));
        }

        // Compares every byte, so the time it takes gives no hint about the password.
        public static bool Matches(string password, string saved)
        {
            var parts = saved.Split(':');
            var expected = Convert.FromBase64String(parts[1]);
            var actual = Derive(password, Convert.FromBase64String(parts[0]));
            return expected.Zip(actual, (a, b) => a ^ b).Sum() == 0;
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return derive.GetBytes(32);
        }
    }
}
