using PersonalFinance.Entities.Enums;
using System;

namespace PersonalFinance.Entities.Requests
{
    public class CreateAccountRequest
    {
        public string AccountName { get; set; }
        public AccountType AccountType { get; set; }
        public string CurrencyCode { get; set; } = "TRY";
        public decimal OpeningBalance { get; set; }
        public decimal? CreditLimit { get; set; }
        public DateTime? OpeningDate { get; set; }
    }

    public class UpdateAccountRequest
    {
        public string AccountName { get; set; }

        /// <summary>Only used for credit cards. Null keeps the current limit.</summary>
        public decimal? CreditLimit { get; set; }
    }

    public class CreateCategoryRequest
    {
        public string CategoryName { get; set; }
        public CategoryType CategoryType { get; set; }
    }

    public class PostTransactionRequest
    {
        public long AccountId { get; set; }
        public long? CategoryId { get; set; }

        /// <summary>Only <see cref="Enums.TransactionType.Income"/> or <see cref="Enums.TransactionType.Expense"/>.</summary>
        public TransactionType TransactionType { get; set; }

        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }
    }

    public class TransferRequest
    {
        public long FromAccountId { get; set; }
        public long ToAccountId { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }
    }

    public class TransactionFilter
    {
        public long? AccountId { get; set; }
        public long? CategoryId { get; set; }
        public TransactionType? TransactionType { get; set; }

        /// <summary>Defaults to posted only. Null returns all statuses.</summary>
        public TransactionStatus? Status { get; set; } = TransactionStatus.Posted;

        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string Search { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class SetBudgetRequest
    {
        public long CategoryId { get; set; }

        /// <summary>Any day of the month; it is truncated to the first day.</summary>
        public DateTime PeriodMonth { get; set; }

        public decimal LimitAmount { get; set; }
    }

    public class CreateSavingsGoalRequest
    {
        public string GoalName { get; set; }
        public decimal TargetAmount { get; set; }
        public DateTime? TargetDate { get; set; }
        public decimal InitialAmount { get; set; }
    }
}
