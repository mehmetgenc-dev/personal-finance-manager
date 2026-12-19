using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Http;
using System.Web.Http.Description;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Controllers
{
    /// <summary>Monthly spending limits per expense category.</summary>
    [RoutePrefix("api/budgets")]
    public class BudgetsController : ApiControllerBase
    {
        private readonly IBudgetService _budgets;
        private readonly IClock _clock;

        public BudgetsController(IBudgetService budgets, IClock clock)
        {
            _budgets = budgets;
            _clock = clock;
        }

        /// <summary>Limit vs. actual spending for a month (status OK / WARNING / EXCEEDED).</summary>
        /// <param name="month">Any day of the month, e.g. 2026-12-01. Defaults to the current month.</param>
        [HttpGet, Route("")]
        public IReadOnlyList<BudgetStatusItem> GetStatus(DateTime? month = null)
        {
            return _budgets.GetStatus(UserId, month ?? _clock.Today);
        }

        /// <summary>Creates the budget, or changes the limit if one exists for the category and month.</summary>
        [HttpPut, Route("")]
        public IdResponse Set(SetBudgetRequest request)
        {
            return new IdResponse { Id = _budgets.Set(UserId, request) };
        }

        /// <summary>Deletes a budget.</summary>
        [HttpDelete, Route("{id:long}")]
        public IHttpActionResult Delete(long id)
        {
            _budgets.Delete(UserId, id);
            return StatusCode(HttpStatusCode.NoContent);
        }
    }

    /// <summary>Savings goals with progress tracking.</summary>
    [RoutePrefix("api/savings-goals")]
    public class SavingsGoalsController : ApiControllerBase
    {
        private readonly ISavingsGoalService _goals;

        public SavingsGoalsController(ISavingsGoalService goals)
        {
            _goals = goals;
        }

        /// <summary>Lists goals with progress and the monthly saving needed.</summary>
        /// <param name="status">Active, Completed or Cancelled; empty returns all.</param>
        [HttpGet, Route("")]
        public IReadOnlyList<SavingsGoal> GetAll(GoalStatus? status = null)
        {
            return _goals.GetAll(UserId, status);
        }

        /// <summary>Creates a savings goal.</summary>
        [HttpPost, Route("")]
        [ResponseType(typeof(IdResponse))]
        public IHttpActionResult Create(CreateSavingsGoalRequest request)
        {
            var id = _goals.Create(UserId, request);
            return Created(new Uri(Request.RequestUri, "/api/savings-goals/" + id), new IdResponse { Id = id });
        }

        /// <summary>Adds money to a goal. The goal is completed when the target is reached.</summary>
        [HttpPost, Route("{id:long}/contributions")]
        public IHttpActionResult AddContribution(long id, ContributionRequest request)
        {
            _goals.AddContribution(UserId, id, request?.Amount ?? 0m);
            return StatusCode(HttpStatusCode.NoContent);
        }

        /// <summary>Cancels an active goal.</summary>
        [HttpPost, Route("{id:long}/cancel")]
        public IHttpActionResult Cancel(long id)
        {
            _goals.Cancel(UserId, id);
            return StatusCode(HttpStatusCode.NoContent);
        }
    }

    public sealed class ContributionRequest
    {
        public decimal Amount { get; set; }
    }

    /// <summary>Dashboard and reports.</summary>
    [RoutePrefix("api/reports")]
    public class ReportsController : ApiControllerBase
    {
        private readonly IReportService _reports;
        private readonly IClock _clock;

        public ReportsController(IReportService reports, IClock clock)
        {
            _reports = reports;
            _clock = clock;
        }

        /// <summary>Assets, debt, net worth and this month's income/expense per currency.</summary>
        [HttpGet, Route("dashboard")]
        public IReadOnlyList<DashboardSummary> GetDashboard()
        {
            return _reports.GetDashboard(UserId);
        }

        /// <summary>Income, expense and savings rate for each month of a year.</summary>
        /// <param name="year">Defaults to the current year.</param>
        /// <param name="currency">TRY, USD, EUR or GBP.</param>
        [HttpGet, Route("monthly-summary")]
        public IReadOnlyList<MonthlySummary> GetMonthlySummary(int? year = null, string currency = "TRY")
        {
            return _reports.GetMonthlySummary(UserId, year ?? _clock.Today.Year, currency);
        }

        /// <summary>Totals per category with their share. Defaults to the current month.</summary>
        [HttpGet, Route("category-breakdown")]
        public IReadOnlyList<CategoryBreakdownItem> GetCategoryBreakdown(
            DateTime? from = null, DateTime? to = null, CategoryType type = CategoryType.Expense, string currency = "TRY")
        {
            return _reports.GetCategoryBreakdown(UserId, from ?? MonthStart(), to ?? _clock.Today, type, currency);
        }

        /// <summary>Account statement with opening balance and running balance. Defaults to the current month.</summary>
        [HttpGet, Route("accounts/{accountId:long}/statement")]
        public AccountStatement GetAccountStatement(long accountId, DateTime? from = null, DateTime? to = null)
        {
            return _reports.GetAccountStatement(UserId, accountId, from ?? MonthStart(), to ?? _clock.Today);
        }

        private DateTime MonthStart()
        {
            return new DateTime(_clock.Today.Year, _clock.Today.Month, 1);
        }
    }

    /// <summary>Time deposit and savings plan calculators (no database access, no user needed).</summary>
    [AllowAnonymous]
    [RoutePrefix("api/calculators")]
    public class CalculatorsController : ApiController
    {
        private readonly IDepositCalculator _calculator;

        public CalculatorsController(IDepositCalculator calculator)
        {
            _calculator = calculator;
        }

        /// <summary>Gross interest, withholding tax (stopaj) and net return of a time deposit.</summary>
        [HttpPost, Route("time-deposit")]
        public TimeDepositResult TimeDeposit(TimeDepositRequest request)
        {
            return _calculator.CalculateTimeDeposit(request);
        }

        /// <summary>Month-by-month projection of a regular savings plan.</summary>
        [HttpPost, Route("savings-plan")]
        public SavingsPlanResult SavingsPlan(SavingsPlanRequest request)
        {
            return _calculator.CalculateSavingsPlan(request);
        }
    }

    /// <summary>Liveness check.</summary>
    [AllowAnonymous]
    [RoutePrefix("api/health")]
    public class HealthController : ApiController
    {
        /// <summary>Returns 200 when the API process is up.</summary>
        [HttpGet, Route("")]
        public object Get()
        {
            return new { status = "ok" };
        }
    }
}
