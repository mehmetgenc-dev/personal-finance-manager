namespace PersonalFinance.Entities.Enums
{
    /// <summary>Kind of money container. Stored as CASH, BANK, CREDIT_CARD, SAVINGS.</summary>
    public enum AccountType
    {
        Cash,
        Bank,
        CreditCard,
        Savings
    }

    /// <summary>Stored as INCOME, EXPENSE.</summary>
    public enum CategoryType
    {
        Income,
        Expense
    }

    /// <summary>Direction of a movement. Stored as OPENING, INCOME, EXPENSE, TRANSFER_IN, TRANSFER_OUT.</summary>
    public enum TransactionType
    {
        Opening,
        Income,
        Expense,
        TransferIn,
        TransferOut
    }

    /// <summary>Stored as POSTED, REVERSED.</summary>
    public enum TransactionStatus
    {
        Posted,
        Reversed
    }

    /// <summary>Stored as OK, WARNING, EXCEEDED.</summary>
    public enum BudgetStatus
    {
        Ok,
        Warning,
        Exceeded
    }

    /// <summary>Stored as ACTIVE, COMPLETED, CANCELLED.</summary>
    public enum GoalStatus
    {
        Active,
        Completed,
        Cancelled
    }
}
