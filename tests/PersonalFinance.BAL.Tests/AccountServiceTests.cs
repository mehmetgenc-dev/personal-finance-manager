using System;
using Moq;
using NUnit.Framework;
using PersonalFinance.BAL.Services;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;
using static PersonalFinance.BAL.Tests.TestData;

namespace PersonalFinance.BAL.Tests
{
    [TestFixture]
    public class AccountServiceTests
    {
        private FakeUnitOfWork _db;
        private AccountService _service;

        [SetUp]
        public void SetUp()
        {
            _db = new FakeUnitOfWork();
            _service = new AccountService(_db.Factory.Object, new FixedClock(Today));
        }

        private static CreateAccountRequest ValidBank() => new CreateAccountRequest
        {
            AccountName = "  Main Bank  ",
            AccountType = AccountType.Bank,
            CurrencyCode = "usd",
            OpeningBalance = 1500.50m
        };

        [Test]
        public void Create_Valid_NormalizesInputAndCommits()
        {
            CreateAccountRequest sent = null;
            _db.Accounts.Setup(r => r.Create(UserId, It.IsAny<CreateAccountRequest>()))
               .Callback<long, CreateAccountRequest>((_, req) => sent = req)
               .Returns(42);

            var id = _service.Create(UserId, ValidBank());

            Assert.That(id, Is.EqualTo(42));
            Assert.That(sent.AccountName, Is.EqualTo("Main Bank"));
            Assert.That(sent.CurrencyCode, Is.EqualTo("USD"));
            _db.VerifyCommitted();
        }

        [TestCase(-1)]
        [TestCase(10.555)]
        public void Create_InvalidOpeningBalance_ThrowsWithoutTouchingDatabase(decimal opening)
        {
            var request = ValidBank();
            request.OpeningBalance = opening;

            var ex = Assert.Throws<ValidationException>(() => _service.Create(UserId, request));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidAmount));
            _db.VerifyDatabaseNotTouched();
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Create_MissingName_Throws(string name)
        {
            var request = ValidBank();
            request.AccountName = name;

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Create_NameTooLong_Throws()
        {
            var request = ValidBank();
            request.AccountName = new string('x', AccountService.MaxNameLength + 1);

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_UnsupportedCurrency_Throws()
        {
            var request = ValidBank();
            request.CurrencyCode = "JPY";

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_FutureOpeningDate_Throws()
        {
            var request = ValidBank();
            request.OpeningDate = Today.AddDays(1);

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_CreditCardWithoutLimit_Throws()
        {
            var request = new CreateAccountRequest { AccountName = "Card", AccountType = AccountType.CreditCard };

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Create_CreditCardWithOpeningBalance_Throws()
        {
            var request = new CreateAccountRequest
            {
                AccountName = "Card",
                AccountType = AccountType.CreditCard,
                CreditLimit = 10000m,
                OpeningBalance = 100m
            };

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_BankAccountWithCreditLimit_Throws()
        {
            var request = ValidBank();
            request.CreditLimit = 5000m;

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_UnknownEnumValue_Throws()
        {
            var request = ValidBank();
            request.AccountType = (AccountType)99;

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_InvalidUserId_Throws()
        {
            Assert.Throws<ValidationException>(() => _service.Create(0, ValidBank()));
        }

        [Test]
        public void Create_RepositoryFails_DoesNotCommitAndDisposes()
        {
            _db.Accounts.Setup(r => r.Create(UserId, It.IsAny<CreateAccountRequest>()))
               .Throws(new ConflictException(ErrorCodes.DuplicateName, "exists"));

            Assert.Throws<ConflictException>(() => _service.Create(UserId, ValidBank()));

            _db.VerifyNotCommitted();
            _db.Uow.Verify(u => u.Dispose(), Times.Once);
        }

        [Test]
        public void Update_CreditLimitOnBankAccount_Throws()
        {
            _db.Accounts.Setup(r => r.GetById(UserId, 5))
               .Returns(new Account { AccountId = 5, AccountType = AccountType.Bank });

            Assert.Throws<ValidationException>(() =>
                _service.Update(UserId, 5, new UpdateAccountRequest { AccountName = "Bank", CreditLimit = 100m }));

            _db.Accounts.Verify(r => r.Update(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<UpdateAccountRequest>()), Times.Never);
            _db.VerifyNotCommitted();
        }

        [Test]
        public void Update_UnknownAccount_ThrowsNotFound()
        {
            _db.Accounts.Setup(r => r.GetById(UserId, 5)).Returns((Account)null);

            var ex = Assert.Throws<NotFoundException>(() =>
                _service.Update(UserId, 5, new UpdateAccountRequest { AccountName = "x" }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.AccountNotFound));
        }

        [Test]
        public void Update_CreditCardLimit_Commits()
        {
            _db.Accounts.Setup(r => r.GetById(UserId, 7))
               .Returns(new Account { AccountId = 7, AccountType = AccountType.CreditCard });

            _service.Update(UserId, 7, new UpdateAccountRequest { AccountName = " Card ", CreditLimit = 20000m });

            _db.Accounts.Verify(r => r.Update(UserId, 7,
                It.Is<UpdateAccountRequest>(u => u.AccountName == "Card" && u.CreditLimit == 20000m)));
            _db.VerifyCommitted();
        }

        [Test]
        public void GetById_Missing_ThrowsNotFound()
        {
            _db.Accounts.Setup(r => r.GetById(UserId, 9)).Returns((Account)null);

            Assert.Throws<NotFoundException>(() => _service.GetById(UserId, 9));
            _db.VerifyNotCommitted();
        }

        [Test]
        public void GetAll_ReadsWithoutCommit()
        {
            _db.Accounts.Setup(r => r.GetAll(UserId, false)).Returns(Array.Empty<Account>());

            _service.GetAll(UserId);

            _db.VerifyNotCommitted();
            _db.Uow.Verify(u => u.Dispose(), Times.Once);
        }
    }
}
