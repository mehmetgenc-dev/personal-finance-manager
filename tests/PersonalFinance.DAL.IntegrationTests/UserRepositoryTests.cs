using System;
using NUnit.Framework;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.DAL.IntegrationTests
{
    [TestFixture]
    public class UserRepositoryTests : IntegrationTestBase
    {
        private const string Hash = "PBKDF2-SHA256$1000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

        private static string NewEmail()
        {
            return "it-" + Guid.NewGuid().ToString("N").Substring(0, 12) + "@example.com";
        }

        [Test]
        public void Register_StoresLowerCaseEmail_AndCanBeFoundCaseInsensitively()
        {
            var email = NewEmail();
            var id = Uow.Users.Register("  " + email.ToUpperInvariant() + " ", " Test User ", Hash);

            var credentials = Uow.Users.FindCredentials(email.ToUpperInvariant());

            Assert.That(credentials.UserId, Is.EqualTo(id));
            Assert.That(credentials.Email, Is.EqualTo(email));
            Assert.That(credentials.FullName, Is.EqualTo("Test User"));
            Assert.That(credentials.PasswordHash, Is.EqualTo(Hash));
        }

        [Test]
        public void Register_SameEmailTwice_IsConflict()
        {
            var email = NewEmail();
            Uow.Users.Register(email, "First", Hash);

            var ex = Assert.Throws<ConflictException>(() => Uow.Users.Register(email.ToUpperInvariant(), "Second", Hash));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.EmailAlreadyRegistered));
        }

        [TestCase("no-at-sign")]
        [TestCase("a@b")]
        public void Register_InvalidEmail_IsRejectedByDatabase(string email)
        {
            var ex = Assert.Throws<ValidationException>(() => Uow.Users.Register(email, "Name", Hash));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidArgument));
        }

        [Test]
        public void FindCredentials_UnknownEmail_ReturnsNull()
        {
            Assert.That(Uow.Users.FindCredentials(NewEmail()), Is.Null);
        }

        [Test]
        public void DemoUser_HasPasswordHash()
        {
            var demo = Uow.Users.FindCredentials(DemoEmail);

            Assert.That(demo.UserId, Is.EqualTo(DemoUserId));
            Assert.That(demo.PasswordHash, Does.StartWith("PBKDF2-SHA256$"));
        }

        [Test]
        public void RecordLogin_SetsLastLogin_AndProfileHasNoHash()
        {
            var id = Uow.Users.Register(NewEmail(), "Login Test", Hash);
            Assert.That(Uow.Users.GetById(id).LastLoginAt, Is.Null);

            Uow.Users.RecordLogin(id);

            var profile = Uow.Users.GetById(id);
            Assert.That(profile.LastLoginAt, Is.Not.Null);
            Assert.That(profile.CreatedAt, Is.GreaterThan(DateTime.Now.AddMinutes(-5)));
        }

        [Test]
        public void RecordLogin_UnknownUser_IsNotFound()
        {
            var ex = Assert.Throws<NotFoundException>(() => Uow.Users.RecordLogin(999999999));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.UserNotFound));
        }

        [Test]
        public void GetById_UnknownUser_ReturnsNull()
        {
            Assert.That(Uow.Users.GetById(999999999), Is.Null);
        }
    }
}
