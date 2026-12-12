using System.Linq;
using NUnit.Framework;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.IntegrationTests
{
    [TestFixture]
    public class AccountRepositoryTests : IntegrationTestBase
    {
        [Test]
        public void GetAll_ReturnsSeededAccounts()
        {
            var accounts = Uow.Accounts.GetAll(DemoUserId);

            Assert.That(accounts.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(accounts.Select(a => a.AccountName), Does.Contain("Main Bank Account"));
        }

        [Test]
        public void GetAll_CreditCard_AvailableBalanceIncludesLimit()
        {
            var card = AccountByName("Credit Card");

            Assert.That(card.AccountType, Is.EqualTo(AccountType.CreditCard));
            Assert.That(card.AvailableBalance, Is.EqualTo(card.Balance + card.CreditLimit.Value));
        }

        [Test]
        public void Create_WithOpeningBalance_ThenGetById_ReturnsAccount()
        {
            var id = Uow.Accounts.Create(DemoUserId, new CreateAccountRequest
            {
                AccountName = "Test Wallet",
                AccountType = AccountType.Cash,
                CurrencyCode = "TRY",
                OpeningBalance = 750.50m
            });

            var account = Uow.Accounts.GetById(DemoUserId, id);

            Assert.That(account, Is.Not.Null);
            Assert.That(account.AccountName, Is.EqualTo("Test Wallet"));
            Assert.That(account.Balance, Is.EqualTo(750.50m));
            Assert.That(account.IsActive, Is.True);
        }

        [Test]
        public void Create_DuplicateName_ThrowsConflictException()
        {
            var ex = Assert.Throws<ConflictException>(() =>
                Uow.Accounts.Create(DemoUserId, new CreateAccountRequest
                {
                    AccountName = "Cash Wallet",
                    AccountType = AccountType.Cash
                }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.DuplicateName));
            Assert.That(ex.Message, Does.Not.StartWith("ORA-"));
        }

        [Test]
        public void Create_CreditCardWithoutLimit_ThrowsValidationException()
        {
            var ex = Assert.Throws<ValidationException>(() =>
                Uow.Accounts.Create(DemoUserId, new CreateAccountRequest
                {
                    AccountName = "Card Without Limit",
                    AccountType = AccountType.CreditCard
                }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidArgument));
        }

        [Test]
        public void Close_AccountWithBalance_ThrowsBusinessRuleException()
        {
            var bank = AccountByName("Main Bank Account");

            var ex = Assert.Throws<BusinessRuleException>(() => Uow.Accounts.Close(DemoUserId, bank.AccountId));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.BalanceNotZero));
        }

        [Test]
        public void Close_EmptyAccount_DeactivatesIt()
        {
            var id = Uow.Accounts.Create(DemoUserId, new CreateAccountRequest
            {
                AccountName = "Empty Account",
                AccountType = AccountType.Bank
            });

            Uow.Accounts.Close(DemoUserId, id);

            Assert.That(Uow.Accounts.GetById(DemoUserId, id).IsActive, Is.False);
            Assert.That(Uow.Accounts.GetAll(DemoUserId).Any(a => a.AccountId == id), Is.False);
        }

        [Test]
        public void GetById_UnknownAccount_ReturnsNull()
        {
            Assert.That(Uow.Accounts.GetById(DemoUserId, 999999999), Is.Null);
        }
    }
}
