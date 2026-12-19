using System;
using Moq;
using NUnit.Framework;
using PersonalFinance.BAL.Security;
using PersonalFinance.BAL.Services;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Tests
{
    [TestFixture]
    public class AuthServiceTests
    {
        private FakeUnitOfWork _db;
        private Mock<IPasswordHasher> _hasher;
        private AuthService _service;

        [SetUp]
        public void SetUp()
        {
            _db = new FakeUnitOfWork();
            _hasher = new Mock<IPasswordHasher>();
            _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(p => "hash-of-" + p);
            _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>()))
                   .Returns<string, string>((p, stored) => stored == "hash-of-" + p);
            _service = new AuthService(_db.Factory.Object, _hasher.Object);
        }

        // ---------- Register ----------

        [Test]
        public void Register_NormalizesInput_StoresHashOnly_AndCommits()
        {
            _db.Users.Setup(u => u.Register("ayse@example.com", "Ayse Yilmaz", "hash-of-Secret123")).Returns(7);
            _db.Users.Setup(u => u.GetById(7)).Returns(new UserProfile { UserId = 7 });

            var profile = _service.Register(new RegisterRequest
            {
                Email = "  Ayse@Example.COM ",
                FullName = " Ayse Yilmaz ",
                Password = "Secret123"
            });

            Assert.That(profile.UserId, Is.EqualTo(7));
            _db.Users.Verify(u => u.Register(It.IsAny<string>(), It.IsAny<string>(), "Secret123"), Times.Never);
            _db.VerifyCommitted();
        }

        [TestCase("not-an-email")]
        [TestCase("a@b")]
        [TestCase("two@@example.com")]
        [TestCase("with space@example.com")]
        [TestCase("")]
        public void Register_InvalidEmail_IsRejectedBeforeDatabase(string email)
        {
            var ex = Assert.Throws<ValidationException>(() => _service.Register(Request(email: email)));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidArgument));
            _db.VerifyDatabaseNotTouched();
        }

        [TestCase("Short1")]          // too short
        [TestCase("onlyletters")]     // no digit
        [TestCase("1234567890")]      // no letter
        public void Register_WeakPassword_IsRejected(string password)
        {
            var ex = Assert.Throws<ValidationException>(() => _service.Register(Request(password: password)));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.WeakPassword));
            _hasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Never);
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Register_TooLongPassword_IsRejected()
        {
            var ex = Assert.Throws<ValidationException>(() => _service.Register(Request(password: new string('a', 128) + "1")));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.WeakPassword));
        }

        [Test]
        public void Register_MissingName_IsRejected()
        {
            Assert.Throws<ValidationException>(() => _service.Register(new RegisterRequest
            {
                Email = "a@example.com",
                Password = "Secret123"
            }));
        }

        [Test]
        public void Register_NullRequest_IsRejected()
        {
            Assert.Throws<ValidationException>(() => _service.Register(null));
        }

        // ---------- Login ----------

        [Test]
        public void Login_RightPassword_RecordsLoginAndCommits()
        {
            _db.Users.Setup(u => u.FindCredentials("ayse@example.com"))
               .Returns(new UserCredentials { UserId = 7, PasswordHash = "hash-of-Secret123" });
            _db.Users.Setup(u => u.GetById(7)).Returns(new UserProfile { UserId = 7 });

            var profile = _service.Login(new LoginRequest { Email = "AYSE@example.com", Password = "Secret123" });

            Assert.That(profile.UserId, Is.EqualTo(7));
            _db.Users.Verify(u => u.RecordLogin(7), Times.Once);
            _db.Uow.Verify(u => u.Commit(), Times.Once);
        }

        [Test]
        public void Login_WrongPassword_ReturnsInvalidCredentials_AndRecordsNothing()
        {
            _db.Users.Setup(u => u.FindCredentials("ayse@example.com"))
               .Returns(new UserCredentials { UserId = 7, PasswordHash = "hash-of-Secret123" });

            var ex = Assert.Throws<UnauthorizedException>(() =>
                _service.Login(new LoginRequest { Email = "ayse@example.com", Password = "Wrong1234" }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidCredentials));
            _db.Users.Verify(u => u.RecordLogin(It.IsAny<long>()), Times.Never);
            _db.Uow.Verify(u => u.Commit(), Times.Never);
        }

        [Test]
        public void Login_UnknownEmail_GivesSameAnswer_AndStillChecksAHash()
        {
            var ex = Assert.Throws<UnauthorizedException>(() =>
                _service.Login(new LoginRequest { Email = "nobody@example.com", Password = "Secret123" }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidCredentials));
            Assert.That(ex.Message, Is.EqualTo("E-mail or password is incorrect."));

            // A dummy hash is checked so the response time does not reveal unknown addresses
            _hasher.Verify(h => h.Verify("Secret123", It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void Login_MissingPassword_IsValidationError()
        {
            Assert.Throws<ValidationException>(() => _service.Login(new LoginRequest { Email = "a@example.com" }));
            _db.VerifyDatabaseNotTouched();
        }

        // ---------- Profile ----------

        [Test]
        public void GetProfile_UnknownUser_IsNotFound()
        {
            var ex = Assert.Throws<NotFoundException>(() => _service.GetProfile(99));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.UserNotFound));
        }

        private static RegisterRequest Request(string email = "a@example.com", string password = "Secret123")
        {
            return new RegisterRequest { Email = email, FullName = "Test User", Password = password };
        }
    }
}
