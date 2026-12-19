using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace PersonalFinance.BAL.Security
{
    /// <summary>Creates and checks password hashes.</summary>
    public interface IPasswordHasher
    {
        string Hash(string password);

        /// <returns>False for a wrong password and for a stored value that is not a valid hash.</returns>
        bool Verify(string password, string storedHash);
    }

    /// <summary>
    /// PBKDF2-HMAC-SHA256 with a random 16-byte salt per password.
    /// Stored as "PBKDF2-SHA256$&lt;iterations&gt;$&lt;salt&gt;$&lt;hash&gt;" (Base64), so the
    /// iteration count can be raised later without breaking existing hashes.
    /// </summary>
    public sealed class PasswordHasher : IPasswordHasher
    {
        public const string Prefix = "PBKDF2-SHA256";

        /// <summary>
        /// OWASP lists 600,000 for PBKDF2-SHA256; on .NET Framework that costs about a second
        /// per login, so a lower value is used. It is stored with every hash and can be raised.
        /// </summary>
        public const int DefaultIterations = 210000;

        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int MinIterations = 1000;

        private readonly int _iterations;

        public PasswordHasher() : this(DefaultIterations) { }

        /// <param name="iterations">Lower values are only meant for fast unit tests.</param>
        public PasswordHasher(int iterations)
        {
            if (iterations < MinIterations) throw new ArgumentOutOfRangeException(nameof(iterations));
            _iterations = iterations;
        }

        public string Hash(string password)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));

            var salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            var key = Pbkdf2.Derive(Encoding.UTF8.GetBytes(password), salt, _iterations, KeySize);
            return string.Join("$", Prefix, _iterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt), Convert.ToBase64String(key));
        }

        public bool Verify(string password, string storedHash)
        {
            if (password == null || string.IsNullOrEmpty(storedHash)) return false;

            var parts = storedHash.Split('$');
            int iterations;
            if (parts.Length != 4
                || parts[0] != Prefix
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations)
                || iterations < MinIterations)
            {
                return false;
            }

            byte[] salt, expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (salt.Length == 0 || expected.Length == 0) return false;

            var actual = Pbkdf2.Derive(Encoding.UTF8.GetBytes(password), salt, iterations, expected.Length);
            return FixedTimeEquals(actual, expected);
        }

        /// <summary>Compares without stopping at the first difference (no timing leak).</summary>
        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;

            var diff = 0;
            for (var i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }
    }

    /// <summary>
    /// PBKDF2 through Windows CNG (bcrypt.dll), which is several times faster than the managed
    /// <see cref="Rfc2898DeriveBytes"/> of .NET Framework. Both give identical output.
    /// </summary>
    internal static class Pbkdf2
    {
        private const int BCRYPT_ALG_HANDLE_HMAC_FLAG = 0x00000008;

        public static byte[] Derive(byte[] password, byte[] salt, int iterations, int length)
        {
            try
            {
                return DeriveNative(password, salt, iterations, length);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                return DeriveManaged(password, salt, iterations, length);
            }
        }

        internal static byte[] DeriveManaged(byte[] password, byte[] salt, int iterations, int length)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return kdf.GetBytes(length);
            }
        }

        internal static byte[] DeriveNative(byte[] password, byte[] salt, int iterations, int length)
        {
            IntPtr algorithm;
            var status = BCryptOpenAlgorithmProvider(out algorithm, "SHA256", null, BCRYPT_ALG_HANDLE_HMAC_FLAG);
            if (status != 0) throw new CryptographicException("BCryptOpenAlgorithmProvider failed: 0x" + status.ToString("X8"));

            try
            {
                var key = new byte[length];
                status = BCryptDeriveKeyPBKDF2(algorithm, password, password.Length, salt, salt.Length,
                    (ulong)iterations, key, key.Length, 0);
                if (status != 0) throw new CryptographicException("BCryptDeriveKeyPBKDF2 failed: 0x" + status.ToString("X8"));
                return key;
            }
            finally
            {
                BCryptCloseAlgorithmProvider(algorithm, 0);
            }
        }

        [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
        private static extern int BCryptOpenAlgorithmProvider(out IntPtr algorithm, string algId, string implementation, int flags);

        [DllImport("bcrypt.dll")]
        private static extern int BCryptCloseAlgorithmProvider(IntPtr algorithm, int flags);

        [DllImport("bcrypt.dll")]
        private static extern int BCryptDeriveKeyPBKDF2(IntPtr prf, byte[] password, int passwordLength,
            byte[] salt, int saltLength, ulong iterations, byte[] derivedKey, int derivedKeyLength, int flags);
    }
}
