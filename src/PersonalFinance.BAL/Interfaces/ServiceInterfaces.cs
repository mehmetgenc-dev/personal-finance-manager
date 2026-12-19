using System;
using System.Collections.Generic;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Interfaces
{
    // The API layer depends on these interfaces only.
    // Every method validates its input and throws a PersonalFinanceException subtype on failure.

    public interface IAccountService
    {
        long Create(long userId, CreateAccountRequest request);
        void Update(long userId, long accountId, UpdateAccountRequest request);
        void Close(long userId, long accountId);
        IReadOnlyList<Account> GetAll(long userId, bool includeInactive = false);

        /// <exception cref="Entities.Exceptions.NotFoundException">Account does not exist.</exception>
        Account GetById(long userId, long accountId);
    }

    public interface ICategoryService
    {
        long Create(long userId, CreateCategoryRequest request);
        void Deactivate(long userId, long categoryId);
        IReadOnlyList<Category> GetAll(long userId, CategoryType? categoryType = null);
    }

    public interface ITransactionService
    {
        /// <summary>Posts an income or expense. Expenses may return a budget alert.</summary>
        PostTransactionResult Post(long userId, PostTransactionRequest request);

        /// <returns>Transfer reference shared by both legs.</returns>
        long Transfer(long userId, TransferRequest request);

        void Reverse(long userId, long transactionId);

        /// <exception cref="Entities.Exceptions.NotFoundException">Transaction does not exist.</exception>
        Transaction GetById(long userId, long transactionId);

        PagedResult<Transaction> Search(long userId, TransactionFilter filter);
    }

    public interface IBudgetService
    {
        long Set(long userId, SetBudgetRequest request);
        void Delete(long userId, long budgetId);
        IReadOnlyList<BudgetStatusItem> GetStatus(long userId, DateTime periodMonth);
    }

    public interface ISavingsGoalService
    {
        long Create(long userId, CreateSavingsGoalRequest request);
        void AddContribution(long userId, long goalId, decimal amount);
        void Cancel(long userId, long goalId);
        IReadOnlyList<SavingsGoal> GetAll(long userId, GoalStatus? status = null);
    }

    public interface IReportService
    {
        IReadOnlyList<DashboardSummary> GetDashboard(long userId);
        IReadOnlyList<MonthlySummary> GetMonthlySummary(long userId, int year, string currencyCode = "TRY");

        IReadOnlyList<CategoryBreakdownItem> GetCategoryBreakdown(
            long userId, DateTime dateFrom, DateTime dateTo,
            CategoryType type = CategoryType.Expense, string currencyCode = "TRY");

        AccountStatement GetAccountStatement(long userId, long accountId, DateTime dateFrom, DateTime dateTo);
    }

    /// <summary>Registration, login and the current user's profile.</summary>
    public interface IAuthService
    {
        /// <exception cref="ConflictException">EMAIL_ALREADY_REGISTERED</exception>
        UserProfile Register(RegisterRequest request);

        /// <exception cref="UnauthorizedException">INVALID_CREDENTIALS (same for unknown e-mail and wrong password)</exception>
        UserProfile Login(LoginRequest request);

        UserProfile GetProfile(long userId);
    }

    /// <summary>Pure calculations, no database access.</summary>
    public interface IDepositCalculator
    {
        TimeDepositResult CalculateTimeDeposit(TimeDepositRequest request);
        SavingsPlanResult CalculateSavingsPlan(SavingsPlanRequest request);
    }
}
