using System.Text;
using NUnit.Framework;
using PersonalFinance.BAL.Security;

namespace PersonalFinance.BAL.Tests
{
    [TestFixture]
    public class PasswordHasherTests
    {
        // Fast hasher for most tests; the format and algorithm are the same.
        private readonly PasswordHasher _hasher = new PasswordHasher(1000);

        [Test]
        public void Hash_HasPrefixIterationsSaltAndKey()
        {
            var parts = _hasher.Hash("Secret123").Split('$');

            Assert.That(parts, Has.Length.EqualTo(4));
            Assert.That(parts[0], Is.EqualTo("PBKDF2-SHA256"));
            Assert.That(parts[1], Is.EqualTo("1000"));
            Assert.That(System.Convert.FromBase64String(parts[2]), Has.Length.EqualTo(16));
            Assert.That(System.Convert.FromBase64String(parts[3]), Has.Length.EqualTo(32));
        }

        [Test]
        public void Hash_UsesNewSaltEveryTime()
        {
            Assert.That(_hasher.Hash("Secret123"), Is.Not.EqualTo(_hasher.Hash("Secret123")));
        }

        [Test]
        public void Verify_AcceptsRightPassword_RejectsWrongOne()
        {
            var hash = _hasher.Hash("Secret123");

            Assert.That(_hasher.Verify("Secret123", hash), Is.True);
            Assert.That(_hasher.Verify("secret123", hash), Is.False);
            Assert.That(_hasher.Verify("Secret1234", hash), Is.False);
            Assert.That(_hasher.Verify("", hash), Is.False);
        }

        [Test]
        public void Verify_UsesIterationsStoredInTheHash()
        {
            var oldHash = new PasswordHasher(2000).Hash("Secret123");

            Assert.That(_hasher.Verify("Secret123", oldHash), Is.True);
        }

        [Test]
        public void Verify_MatchesDemoUserHashInSeedScript()
        {
            // Same value as database/11_seed.sql and migrations/001_user_authentication.sql
            const string seedHash =
                "PBKDF2-SHA256$210000$O/vrB3dNlbcCzacWfdiIMQ==$T8QyKv7MLZyKOyqLEEZ7qxVklcZlm1oBAvM8QjjX2DQ=";

            Assert.That(new PasswordHasher().Verify("Demo123!", seedHash), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("LOCKED")]
        [TestCase("PBKDF2-SHA1$1000$AAAA$AAAA")]
        [TestCase("PBKDF2-SHA256$10$AAAAAAAAAAAAAAAAAAAAAA==$AAAA")]
        [TestCase("PBKDF2-SHA256$1000$not base64$AAAA")]
        [TestCase("PBKDF2-SHA256$abc$AAAA$AAAA")]
        public void Verify_InvalidStoredValue_ReturnsFalse(string stored)
        {
            Assert.That(_hasher.Verify("Secret123", stored), Is.False);
        }

        [Test]
        public void NativeAndManagedPbkdf2_GiveSameResult()
        {
            var password = Encoding.UTF8.GetBytes("Şifre-123 ğüİ");
            var salt = Encoding.ASCII.GetBytes("0123456789abcdef");

            Assert.That(Pbkdf2.DeriveNative(password, salt, 5000, 32),
                Is.EqualTo(Pbkdf2.DeriveManaged(password, salt, 5000, 32)));
        }
    }
}
