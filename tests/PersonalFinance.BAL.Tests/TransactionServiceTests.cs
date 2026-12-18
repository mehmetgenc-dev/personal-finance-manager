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
    public class TransactionServiceTests
    {
        private const long GroceriesId = 12;

        private FakeUnitOfWork _db;
        private TransactionService _service;

        [SetUp]
        public void SetUp()
        {
            _db = new FakeUnitOfWork();
            _service = new TransactionService(_db.Factory.Object, new FixedClock(Today));
            _db.Transactions.Setup(r => r.Post(UserId, It.IsAny<PostTransactionRequest>())).Returns(100);
        }

        private static PostTransactionRequest Expense(decimal amount = 250m) => new PostTransactionRequest
        {
            AccountId = 1,
            CategoryId = GroceriesId,
            TransactionType = TransactionType.Expense,
            Amount = amount,
            TransactionDate = Today.AddHours(15),
            Description = "  Weekly groceries "
        };

        private void BudgetIs(BudgetStatus status, decimal spent, decimal limit = 1000m)
        {
            _db.Budgets.Setup(r => r.GetStatus(UserId, It.IsAny<DateTime>())).Returns(new[]
            {
                new BudgetStatusItem
                {
                    BudgetId = 3,
                    CategoryId = GroceriesId,
                    CategoryName = "Groceries",
                    LimitAmount = limit,
                    SpentAmount = spent,
                    RemainingAmount = limit - spent,
                    UsagePercent = Math.Round(spent / limit * 100, 1),
                    Status = status
                }
            });
        }

        // ---------- Validation ----------

        [TestCase(0)]
        [TestCase(-5)]
        [TestCase(1.001)]
        public void Post_InvalidAmount_ThrowsWithoutTouchingDatabase(decimal amount)
        {
            var ex = Assert.Throws<ValidationException>(() => _service.Post(UserId, Expense(amount)));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidAmount));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Post_FutureDate_Throws()
        {
            var request = Expense();
            request.TransactionDate = Today.AddDays(1);

            Assert.Throws<ValidationException>(() => _service.Post(UserId, request));
            _db.VerifyDatabaseNotTouched();
        }

        [TestCase(TransactionType.TransferIn)]
        [TestCase(TransactionType.TransferOut)]
        [TestCase(TransactionType.Opening)]
        public void Post_NonIncomeExpenseType_Throws(TransactionType type)
        {
            var request = Expense();
            request.TransactionType = type;

            Assert.Throws<ValidationException>(() => _service.Post(UserId, request));
        }

        [Test]
        public void Post_DescriptionTooLong_Throws()
        {
            var request = Expense();
            request.Description = new string('a', TransactionService.MaxDescriptionLength + 1);

            Assert.Throws<ValidationException>(() => _service.Post(UserId, request));
        }

        [Test]
        public void Post_NullRequest_Throws()
        {
            Assert.Throws<ValidationException>(() => _service.Post(UserId, null));
        }

        // ---------- Posting and budget alerts ----------

        [Test]
        public void Post_Valid_SendsNormalizedRequestAndCommits()
        {
            BudgetIs(BudgetStatus.Ok, 300m);

            var result = _service.Post(UserId, Expense());

            Assert.That(result.TransactionId, Is.EqualTo(100));
            _db.Transactions.Verify(r => r.Post(UserId, It.Is<PostTransactionRequest>(p =>
                p.Description == "Weekly groceries" && p.TransactionDate == Today)));
            _db.VerifyCommitted();
        }

        [Test]
        public void Post_ExpenseWithBudgetOk_ReturnsNoAlert()
        {
            BudgetIs(BudgetStatus.Ok, 300m);

            var result = _service.Post(UserId, Expense());

            Assert.That(result.BudgetAlert, Is.Null);
        }

        [Test]
        public void Post_ExpenseReachingWarning_ReturnsWarningAlert()
        {
            BudgetIs(BudgetStatus.Warning, 850m);

            var result = _service.Post(UserId, Expense());

            Assert.That(result.BudgetAlert, Is.Not.Null);
            Assert.That(result.BudgetAlert.Status, Is.EqualTo(BudgetStatus.Warning));
            Assert.That(result.BudgetAlert.Message, Is.EqualTo("The Groceries budget is 85% used (850.00 spent of 1,000.00)."));
            _db.VerifyCommitted();
        }

        [Test]
        public void Post_ExpenseExceedingBudget_StillCommitsAndReturnsExceededAlert()
        {
            BudgetIs(BudgetStatus.Exceeded, 1200m);

            var result = _service.Post(UserId, Expense());

            Assert.That(result.BudgetAlert.Status, Is.EqualTo(BudgetStatus.Exceeded));
            Assert.That(result.BudgetAlert.Message, Does.Contain("exceeded by 200.00"));
            _db.VerifyCommitted();
        }

        [Test]
        public void Post_ExpenseInCategoryWithoutBudget_ReturnsNoAlert()
        {
            _db.Budgets.Setup(r => r.GetStatus(UserId, It.IsAny<DateTime>())).Returns(Array.Empty<BudgetStatusItem>());

            Assert.That(_service.Post(UserId, Expense()).BudgetAlert, Is.Null);
        }

        [Test]
        public void Post_Income_DoesNotCheckBudgets()
        {
            var request = Expense();
            request.TransactionType = TransactionType.Income;

            _service.Post(UserId, request);

            _db.Budgets.Verify(r => r.GetStatus(It.IsAny<long>(), It.IsAny<DateTime>()), Times.Never);
        }

        [Test]
        public void Post_RepositoryThrowsInsufficientFunds_DoesNotCommit()
        {
            _db.Transactions.Setup(r => r.Post(UserId, It.IsAny<PostTransactionRequest>()))
               .Throws(new InsufficientFundsException("No money"));

            Assert.Throws<InsufficientFundsException>(() => _service.Post(UserId, Expense()));

            _db.VerifyNotCommitted();
            _db.Uow.Verify(u => u.Dispose(), Times.Once);
        }

        // ---------- Transfers ----------

        [Test]
        public void Transfer_SameAccount_ThrowsWithSpecificCode()
        {
            var ex = Assert.Throws<ValidationException>(() => _service.Transfer(UserId, new TransferRequest
            {
                FromAccountId = 4,
                ToAccountId = 4,
                Amount = 10m,
                TransactionDate = Today
            }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.SameAccountTransfer));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Transfer_Valid_Commits()
        {
            _db.Transactions.Setup(r => r.Transfer(UserId, It.IsAny<TransferRequest>())).Returns(1001);

            var reference = _service.Transfer(UserId, new TransferRequest
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = 500m,
                TransactionDate = Today
            });

            Assert.That(reference, Is.EqualTo(1001));
            _db.VerifyCommitted();
        }

        // ---------- Queries ----------

        [Test]
        public void GetById_Missing_ThrowsNotFound()
        {
            _db.Transactions.Setup(r => r.GetById(UserId, 77)).Returns((Transaction)null);

            var ex = Assert.Throws<NotFoundException>(() => _service.GetById(UserId, 77));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.TransactionNotFound));
        }

        [TestCase(0, 20)]
        [TestCase(1, 0)]
        [TestCase(1, 101)]
        public void Search_InvalidPaging_Throws(int page, int pageSize)
        {
            Assert.Throws<ValidationException>(() =>
                _service.Search(UserId, new TransactionFilter { Page = page, PageSize = pageSize }));
        }

        [Test]
        public void Search_InvertedDateRange_Throws()
        {
            Assert.Throws<ValidationException>(() => _service.Search(UserId, new TransactionFilter
            {
                DateFrom = Today,
                DateTo = Today.AddDays(-1)
            }));
        }

        [Test]
        public void Search_NullFilter_UsesDefaultsAndBlankSearchBecomesNull()
        {
            _db.Transactions.Setup(r => r.Search(UserId, It.IsAny<TransactionFilter>()))
               .Returns(new PagedResult<Transaction>(Array.Empty<Transaction>(), 0, 1, 20));

            _service.Search(UserId, null);
            _service.Search(UserId, new TransactionFilter { Search = "   " });

            _db.Transactions.Verify(r => r.Search(UserId, It.Is<TransactionFilter>(f =>
                f.Page == 1 && f.PageSize == 20 && f.Search == null)), Times.Exactly(2));
            _db.VerifyNotCommitted();
        }
    }
}
