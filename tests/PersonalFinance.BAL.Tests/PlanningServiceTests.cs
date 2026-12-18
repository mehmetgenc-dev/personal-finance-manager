using System;
using Moq;
using NUnit.Framework;
using PersonalFinance.BAL.Services;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Requests;
using static PersonalFinance.BAL.Tests.TestData;

namespace PersonalFinance.BAL.Tests
{
    [TestFixture]
    public class BudgetServiceTests
    {
        private FakeUnitOfWork _db;
        private BudgetService _service;

        [SetUp]
        public void SetUp()
        {
            _db = new FakeUnitOfWork();
            _service = new BudgetService(_db.Factory.Object, new FixedClock(Today));
        }

        [Test]
        public void Set_AnyDayOfMonth_IsSentAsFirstDayOfMonth()
        {
            _db.Budgets.Setup(r => r.Set(UserId, It.IsAny<SetBudgetRequest>())).Returns(8);

            var id = _service.Set(UserId, new SetBudgetRequest
            {
                CategoryId = 3,
                PeriodMonth = new DateTime(2026, 6, 27, 14, 30, 0),
                LimitAmount = 6000m
            });

            Assert.That(id, Is.EqualTo(8));
            _db.Budgets.Verify(r => r.Set(UserId, It.Is<SetBudgetRequest>(b => b.PeriodMonth == new DateTime(2026, 6, 1))));
            _db.VerifyCommitted();
        }

        [TestCase(0)]
        [TestCase(-100)]
        [TestCase(99.999)]
        public void Set_InvalidLimit_Throws(decimal limit)
        {
            Assert.Throws<ValidationException>(() => _service.Set(UserId, new SetBudgetRequest
            {
                CategoryId = 3,
                PeriodMonth = Today,
                LimitAmount = limit
            }));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Set_TooFarAhead_Throws()
        {
            Assert.Throws<ValidationException>(() => _service.Set(UserId, new SetBudgetRequest
            {
                CategoryId = 3,
                PeriodMonth = Today.AddMonths(BudgetService.MaxMonthsAhead + 1),
                LimitAmount = 100m
            }));
        }

        [Test]
        public void GetStatus_NormalizesMonth()
        {
            _service.GetStatus(UserId, new DateTime(2026, 2, 17));

            _db.Budgets.Verify(r => r.GetStatus(UserId, new DateTime(2026, 2, 1)));
        }
    }

    [TestFixture]
    public class SavingsGoalServiceTests
    {
        private FakeUnitOfWork _db;
        private SavingsGoalService _service;

        [SetUp]
        public void SetUp()
        {
            _db = new FakeUnitOfWork();
            _service = new SavingsGoalService(_db.Factory.Object, new FixedClock(Today));
        }

        private static CreateSavingsGoalRequest Valid() => new CreateSavingsGoalRequest
        {
            GoalName = " New Laptop ",
            TargetAmount = 60000m,
            InitialAmount = 15000m,
            TargetDate = Today.AddMonths(6)
        };

        [Test]
        public void Create_Valid_Commits()
        {
            _db.SavingsGoals.Setup(r => r.Create(UserId, It.IsAny<CreateSavingsGoalRequest>())).Returns(4);

            Assert.That(_service.Create(UserId, Valid()), Is.EqualTo(4));
            _db.SavingsGoals.Verify(r => r.Create(UserId, It.Is<CreateSavingsGoalRequest>(g => g.GoalName == "New Laptop")));
            _db.VerifyCommitted();
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Create_TargetDateTodayOrPast_Throws(int daysFromToday)
        {
            var request = Valid();
            request.TargetDate = Today.AddDays(daysFromToday);

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void Create_TargetDateTooFarAhead_Throws()
        {
            var request = Valid();
            request.TargetDate = Today.AddYears(SavingsGoalService.MaxYearsAhead).AddDays(1);

            Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_WithoutTargetDate_IsAllowed()
        {
            var request = Valid();
            request.TargetDate = null;

            Assert.DoesNotThrow(() => _service.Create(UserId, request));
        }

        [Test]
        public void Create_InitialAmountReachesTarget_Throws()
        {
            var request = Valid();
            request.InitialAmount = request.TargetAmount;

            var ex = Assert.Throws<ValidationException>(() => _service.Create(UserId, request));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidAmount));
        }

        [TestCase(0)]
        [TestCase(-50)]
        public void AddContribution_NotPositive_Throws(decimal amount)
        {
            Assert.Throws<ValidationException>(() => _service.AddContribution(UserId, 4, amount));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void AddContribution_Valid_Commits()
        {
            _service.AddContribution(UserId, 4, 2500m);

            _db.SavingsGoals.Verify(r => r.AddContribution(UserId, 4, 2500m));
            _db.VerifyCommitted();
        }
    }

    [TestFixture]
    public class ReportServiceTests
    {
        private FakeUnitOfWork _db;
        private ReportService _service;

        [SetUp]
        public void SetUp()
        {
            _db = new FakeUnitOfWork();
            _service = new ReportService(_db.Factory.Object, new FixedClock(Today));
        }

        [TestCase(1999)]
        [TestCase(2028)]
        public void MonthlySummary_YearOutOfRange_Throws(int year)
        {
            Assert.Throws<ValidationException>(() => _service.GetMonthlySummary(UserId, year));
        }

        [Test]
        public void MonthlySummary_LowerCaseCurrency_IsNormalized()
        {
            _service.GetMonthlySummary(UserId, 2026, "eur");

            _db.Reports.Verify(r => r.GetMonthlySummary(UserId, 2026, "EUR"));
        }

        [Test]
        public void CategoryBreakdown_InvertedRange_Throws()
        {
            Assert.Throws<ValidationException>(() =>
                _service.GetCategoryBreakdown(UserId, Today, Today.AddDays(-1)));
            _db.VerifyDatabaseNotTouched();
        }

        [Test]
        public void AccountStatement_RangeTooLong_Throws()
        {
            Assert.Throws<ValidationException>(() =>
                _service.GetAccountStatement(UserId, 1, Today.AddDays(-ReportService.MaxRangeDays - 1), Today));
        }

        [Test]
        public void CategoryBreakdown_PassesDatesWithoutTime()
        {
            _service.GetCategoryBreakdown(UserId, Today.AddHours(10), Today.AddHours(20), CategoryType.Income, "TRY");

            _db.Reports.Verify(r => r.GetCategoryBreakdown(UserId, Today, Today, CategoryType.Income, "TRY"));
        }
    }
}
