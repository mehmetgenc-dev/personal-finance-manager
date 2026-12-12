using System;
using NUnit.Framework;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.IntegrationTests
{
    [TestFixture]
    public class TransactionRepositoryTests : IntegrationTestBase
    {
        [Test]
        public void Post_Expense_DecreasesBalance()
        {
            var bank = AccountByName("Main Bank Account");

            var id = Uow.Transactions.Post(DemoUserId, new PostTransactionRequest
            {
                AccountId = bank.AccountId,
                TransactionType = TransactionType.Expense,
                Amount = 123.45m,
                TransactionDate = DateTime.Today,
                Description = "Integration test expense"
            });

            Assert.That(id, Is.GreaterThan(0));
            Assert.That(BalanceOf(bank.AccountId), Is.EqualTo(bank.Balance - 123.45m));

            var txn = Uow.Transactions.GetById(DemoUserId, id);
            Assert.That(txn.TransactionType, Is.EqualTo(TransactionType.Expense));
            Assert.That(txn.SignedAmount, Is.EqualTo(-123.45m));
            Assert.That(txn.Status, Is.EqualTo(TransactionStatus.Posted));
        }

        [Test]
        public void Post_ExpenseLargerThanBalance_ThrowsInsufficientFunds()
        {
            var cash = AccountByName("Cash Wallet");

            var ex = Assert.Throws<InsufficientFundsException>(() =>
                Uow.Transactions.Post(DemoUserId, new PostTransactionRequest
                {
                    AccountId = cash.AccountId,
                    TransactionType = TransactionType.Expense,
                    Amount = cash.Balance + 1000m,
                    TransactionDate = DateTime.Today
                }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InsufficientFunds));
            Assert.That(BalanceOf(cash.AccountId), Is.EqualTo(cash.Balance), "Balance must not change");
        }

        [Test]
        public void Post_FutureDate_ThrowsValidationException()
        {
            var bank = AccountByName("Main Bank Account");

            Assert.Throws<ValidationException>(() =>
                Uow.Transactions.Post(DemoUserId, new PostTransactionRequest
                {
                    AccountId = bank.AccountId,
                    TransactionType = TransactionType.Income,
                    Amount = 10m,
                    TransactionDate = DateTime.Today.AddDays(1)
                }));
        }

        [Test]
        public void Transfer_MovesMoneyBetweenAccounts()
        {
            var bank = AccountByName("Main Bank Account");
            var cash = AccountByName("Cash Wallet");

            var transferRef = Uow.Transactions.Transfer(DemoUserId, new TransferRequest
            {
                FromAccountId = bank.AccountId,
                ToAccountId = cash.AccountId,
                Amount = 500m,
                TransactionDate = DateTime.Today
            });

            Assert.That(transferRef, Is.GreaterThan(0));
            Assert.That(BalanceOf(bank.AccountId), Is.EqualTo(bank.Balance - 500m));
            Assert.That(BalanceOf(cash.AccountId), Is.EqualTo(cash.Balance + 500m));
        }

        [Test]
        public void Transfer_SameAccount_ThrowsValidationException()
        {
            var bank = AccountByName("Main Bank Account");

            var ex = Assert.Throws<ValidationException>(() =>
                Uow.Transactions.Transfer(DemoUserId, new TransferRequest
                {
                    FromAccountId = bank.AccountId,
                    ToAccountId = bank.AccountId,
                    Amount = 1m,
                    TransactionDate = DateTime.Today
                }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.SameAccountTransfer));
        }

        [Test]
        public void Transfer_DifferentCurrencies_ThrowsBusinessRuleException()
        {
            var bank = AccountByName("Main Bank Account");
            var usd = AccountByName("USD Account");

            var ex = Assert.Throws<BusinessRuleException>(() =>
                Uow.Transactions.Transfer(DemoUserId, new TransferRequest
                {
                    FromAccountId = bank.AccountId,
                    ToAccountId = usd.AccountId,
                    Amount = 1m,
                    TransactionDate = DateTime.Today
                }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.CurrencyMismatch));
        }

        [Test]
        public void Reverse_Transfer_RestoresBothBalancesAndCannotBeRepeated()
        {
            var bank = AccountByName("Main Bank Account");
            var savings = AccountByName("Savings Account");

            var transferRef = Uow.Transactions.Transfer(DemoUserId, new TransferRequest
            {
                FromAccountId = bank.AccountId,
                ToAccountId = savings.AccountId,
                Amount = 1000m,
                TransactionDate = DateTime.Today
            });

            // Newest transaction of the bank account is the TRANSFER_OUT leg we just created
            var leg = Uow.Transactions.Search(DemoUserId, new TransactionFilter
            {
                AccountId = bank.AccountId,
                PageSize = 1
            }).Items[0];
            Assert.That(leg.TransferRef, Is.EqualTo(transferRef));

            Uow.Transactions.Reverse(DemoUserId, leg.TransactionId);

            Assert.That(BalanceOf(bank.AccountId), Is.EqualTo(bank.Balance));
            Assert.That(BalanceOf(savings.AccountId), Is.EqualTo(savings.Balance));
            Assert.That(Uow.Transactions.GetById(DemoUserId, leg.TransactionId).Status,
                        Is.EqualTo(TransactionStatus.Reversed));

            var ex = Assert.Throws<BusinessRuleException>(() =>
                Uow.Transactions.Reverse(DemoUserId, leg.TransactionId));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.AlreadyReversed));
        }

        [Test]
        public void Reverse_UnknownTransaction_ThrowsNotFoundException()
        {
            var ex = Assert.Throws<NotFoundException>(() => Uow.Transactions.Reverse(DemoUserId, 999999999));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.TransactionNotFound));
        }

        [Test]
        public void Search_ReturnsPagedResultWithTotalCount()
        {
            var page = Uow.Transactions.Search(DemoUserId, new TransactionFilter { Page = 1, PageSize = 5 });

            Assert.That(page.Items.Count, Is.LessThanOrEqualTo(5));
            Assert.That(page.TotalCount, Is.GreaterThan(5), "Seed data should contain more than 5 transactions");
            Assert.That(page.TotalPages, Is.EqualTo((page.TotalCount + 4) / 5));
        }

        [Test]
        public void Search_ByType_ReturnsOnlyThatType()
        {
            var page = Uow.Transactions.Search(DemoUserId, new TransactionFilter
            {
                TransactionType = TransactionType.Income,
                PageSize = 50
            });

            Assert.That(page.Items, Is.Not.Empty);
            Assert.That(page.Items, Has.All.Property("TransactionType").EqualTo(TransactionType.Income));
        }
    }
}
