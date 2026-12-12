using System;
using System.Linq;
using NUnit.Framework;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.IntegrationTests
{
    [TestFixture]
    public class ReportAndPlanningTests : IntegrationTestBase
    {
        private static DateTime HistoryStart => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-4);

        [Test]
        public void Dashboard_ReturnsOneRowPerCurrency()
        {
            var rows = Uow.Reports.GetDashboard(DemoUserId);

            Assert.That(rows.Select(r => r.CurrencyCode), Is.EquivalentTo(new[] { "TRY", "USD" }));
            var tryRow = rows.Single(r => r.CurrencyCode == "TRY");
            Assert.That(tryRow.NetWorth, Is.EqualTo(tryRow.TotalAssets - tryRow.TotalDebt));
        }

        [Test]
        public void MonthlySummary_Returns12Months()
        {
            var months = Uow.Reports.GetMonthlySummary(DemoUserId, DateTime.Today.Year);

            Assert.That(months.Count, Is.EqualTo(12));
            Assert.That(months, Has.All.Matches<MonthlySummary>(m => m.Net == m.Income - m.Expense));
        }

        [Test]
        public void CategoryBreakdown_SharesAddUpTo100()
        {
            var items = Uow.Reports.GetCategoryBreakdown(DemoUserId, HistoryStart, DateTime.Today);

            Assert.That(items, Is.Not.Empty);
            Assert.That(items.Sum(i => i.SharePercent), Is.EqualTo(100m).Within(0.1m));
        }

        [Test]
        public void AccountStatement_ClosingBalanceEqualsCurrentBalance()
        {
            var bank = AccountByName("Main Bank Account");

            var statement = Uow.Reports.GetAccountStatement(DemoUserId, bank.AccountId, HistoryStart, DateTime.Today);

            Assert.That(statement.Lines, Is.Not.Empty);
            Assert.That(statement.ClosingBalance, Is.EqualTo(bank.Balance));
            Assert.That(statement.OpeningBalance + statement.Lines.Sum(l => l.SignedAmount),
                        Is.EqualTo(statement.ClosingBalance));
        }

        [Test]
        public void BudgetStatus_ReturnsSeededBudgetsForCurrentMonth()
        {
            var budgets = Uow.Budgets.GetStatus(DemoUserId, DateTime.Today);

            Assert.That(budgets.Count, Is.EqualTo(5));
            foreach (var b in budgets)
            {
                Assert.That(b.RemainingAmount, Is.EqualTo(b.LimitAmount - b.SpentAmount));
            }
        }

        [Test]
        public void SetBudget_SameCategoryAndMonth_UpdatesInsteadOfInserting()
        {
            var groceries = Uow.Categories.GetAll(DemoUserId, CategoryType.Expense)
                               .Single(c => c.CategoryName == "Groceries");

            var request = new SetBudgetRequest
            {
                CategoryId = groceries.CategoryId,
                PeriodMonth = DateTime.Today,
                LimitAmount = 7777m
            };
            var id1 = Uow.Budgets.Set(DemoUserId, request);
            var id2 = Uow.Budgets.Set(DemoUserId, request);

            Assert.That(id2, Is.EqualTo(id1));
            Assert.That(Uow.Budgets.GetStatus(DemoUserId, DateTime.Today)
                           .Single(b => b.BudgetId == id1).LimitAmount, Is.EqualTo(7777m));
        }

        [Test]
        public void SetBudget_OnIncomeCategory_ThrowsValidationException()
        {
            var salary = Uow.Categories.GetAll(DemoUserId, CategoryType.Income)
                            .Single(c => c.CategoryName == "Salary");

            var ex = Assert.Throws<ValidationException>(() => Uow.Budgets.Set(DemoUserId, new SetBudgetRequest
            {
                CategoryId = salary.CategoryId,
                PeriodMonth = DateTime.Today,
                LimitAmount = 100m
            }));

            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.InvalidCategory));
        }

        [Test]
        public void SavingsGoal_ContributionReachingTarget_CompletesGoal()
        {
            var id = Uow.SavingsGoals.Create(DemoUserId, new CreateSavingsGoalRequest
            {
                GoalName = "Test Goal",
                TargetAmount = 1000m,
                TargetDate = DateTime.Today.AddMonths(3),
                InitialAmount = 400m
            });

            Uow.SavingsGoals.AddContribution(DemoUserId, id, 600m);

            var goal = Uow.SavingsGoals.GetAll(DemoUserId).Single(g => g.GoalId == id);
            Assert.That(goal.Status, Is.EqualTo(GoalStatus.Completed));
            Assert.That(goal.ProgressPercent, Is.EqualTo(100m));

            var ex = Assert.Throws<BusinessRuleException>(() => Uow.SavingsGoals.AddContribution(DemoUserId, id, 1m));
            Assert.That(ex.ErrorCode, Is.EqualTo(ErrorCodes.GoalNotActive));
        }

        [Test]
        public void Categories_IncludeSystemAndUserDefined()
        {
            var categories = Uow.Categories.GetAll(DemoUserId);

            Assert.That(categories.Any(c => c.IsSystem), Is.True);
            Assert.That(categories.Any(c => !c.IsSystem && c.CategoryName == "Pets"), Is.True);
        }
    }
}
