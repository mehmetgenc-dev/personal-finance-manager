using PersonalFinance.Entities.Enums;
using System;
using System.Collections.Generic;

namespace PersonalFinance.Entities.Models
{
    public class Account
    {
        public long AccountId { get; set; }
        public string AccountName { get; set; }
        public AccountType AccountType { get; set; }
        public string CurrencyCode { get; set; }
        public decimal Balance { get; set; }
        public decimal? CreditLimit { get; set; }

        /// <summary>Balance plus unused credit limit.</summary>
        public decimal AvailableBalance { get; set; }

        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class Category
    {
        public long CategoryId { get; set; }
        public string CategoryName { get; set; }
        public CategoryType CategoryType { get; set; }

        /// <summary>True for default categories shared by all users.</summary>
        public bool IsSystem { get; set; }
    }

    public class Transaction
    {
        public long TransactionId { get; set; }
        public long AccountId { get; set; }
        public string AccountName { get; set; }
        public string CurrencyCode { get; set; }
        public long? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public TransactionType TransactionType { get; set; }

        /// <summary>Always positive.</summary>
        public decimal Amount { get; set; }

        /// <summary>Positive for money in, negative for money out.</summary>
        public decimal SignedAmount { get; set; }

        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }

        /// <summary>Shared by both legs of a transfer.</summary>
        public long? TransferRef { get; set; }

        public TransactionStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class BudgetStatusItem
    {
        public long BudgetId { get; set; }
        public long CategoryId { get; set; }
        public string CategoryName { get; set; }
        public DateTime PeriodMonth { get; set; }
        public decimal LimitAmount { get; set; }
        public decimal SpentAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal UsagePercent { get; set; }
        public BudgetStatus Status { get; set; }
    }

    public class SavingsGoal
    {
        public long GoalId { get; set; }
        public string GoalName { get; set; }
        public decimal TargetAmount { get; set; }
        public decimal CurrentAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal ProgressPercent { get; set; }
        public DateTime? TargetDate { get; set; }
        public int? MonthsLeft { get; set; }

        /// <summary>Monthly saving needed to reach the target by the target date.</summary>
        public decimal? MonthlyNeeded { get; set; }

        public GoalStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Dashboard figures for one currency.</summary>
    public class DashboardSummary
    {
        public string CurrencyCode { get; set; }
        public int AccountCount { get; set; }
        public decimal TotalAssets { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal NetWorth { get; set; }
        public decimal MonthIncome { get; set; }
        public decimal MonthExpense { get; set; }
    }

    public class MonthlySummary
    {
        public DateTime MonthStart { get; set; }
        public string MonthLabel { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public decimal Net { get; set; }
        public decimal? SavingsRatePercent { get; set; }
    }

    public class CategoryBreakdownItem
    {
        public long? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal SharePercent { get; set; }
    }

    public class StatementLine
    {
        public long TransactionId { get; set; }
        public DateTime TransactionDate { get; set; }
        public TransactionType TransactionType { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public decimal SignedAmount { get; set; }
        public decimal RunningBalance { get; set; }
    }

    public class AccountStatement
    {
        public long AccountId { get; set; }
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        public IReadOnlyList<StatementLine> Lines { get; set; }
    }

    /// <summary>Outcome of posting an income or expense.</summary>
    public class PostTransactionResult
    {
        public long TransactionId { get; set; }

        /// <summary>
        /// Set when an expense brings its category budget to WARNING or EXCEEDED.
        /// The transaction is saved either way; this is information for the user.
        /// </summary>
        public BudgetAlert BudgetAlert { get; set; }
    }

    public class BudgetAlert
    {
        public long BudgetId { get; set; }
        public long CategoryId { get; set; }
        public string CategoryName { get; set; }
        public BudgetStatus Status { get; set; }
        public decimal LimitAmount { get; set; }
        public decimal SpentAmount { get; set; }
        public decimal UsagePercent { get; set; }
        public string Message { get; set; }
    }

    public class PagedResult<T>
    {
        public PagedResult(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
        {
            Items = items;
            TotalCount = totalCount;
            Page = page;
            PageSize = pageSize;
        }

        public IReadOnlyList<T> Items { get; }
        public int TotalCount { get; }
        public int Page { get; }
        public int PageSize { get; }
        public int TotalPages => PageSize == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
    }

}
