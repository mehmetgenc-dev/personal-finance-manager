using System;
using System.Collections.Generic;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Entities.Interfaces
{
    /// <summary>
    /// A database transaction spanning one business operation.
    /// Nothing is saved until <see cref="Commit"/>; disposing without commit rolls back.
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        IAccountRepository Accounts { get; }
        ICategoryRepository Categories { get; }
        ITransactionRepository Transactions { get; }
        IBudgetRepository Budgets { get; }
        ISavingsGoalRepository SavingsGoals { get; }
        IReportRepository Reports { get; }
        IUserRepository Users { get; }

        void Commit();
        void Rollback();
    }

    public interface IUnitOfWorkFactory
    {
        IUnitOfWork Create();
    }

    /// <summary>PKG_USER</summary>
    public interface IUserRepository
    {
        /// <returns>The new user id.</returns>
        long Register(string email, string fullName, string passwordHash);

        /// <returns>Login data, or null if no user has this e-mail address.</returns>
        UserCredentials FindCredentials(string email);

        void RecordLogin(long userId);

        /// <returns>The profile, or null if the user does not exist.</returns>
        UserProfile GetById(long userId);
    }

    /// <summary>PKG_ACCOUNT</summary>
    public interface IAccountRepository
    {
        long Create(long userId, CreateAccountRequest request);
        void Update(long userId, long accountId, UpdateAccountRequest request);
        void Close(long userId, long accountId);
        IReadOnlyList<Account> GetAll(long userId, bool includeInactive = false);

        /// <returns>The account, or null if it does not exist or belongs to another user.</returns>
        Account GetById(long userId, long accountId);
    }

    /// <summary>PKG_CATEGORY</summary>
    public interface ICategoryRepository
    {
        long Create(long userId, CreateCategoryRequest request);
        void Deactivate(long userId, long categoryId);
        IReadOnlyList<Category> GetAll(long userId, CategoryType? categoryType = null);
    }

    /// <summary>PKG_TRANSACTION</summary>
    public interface ITransactionRepository
    {
        /// <returns>New transaction id.</returns>
        long Post(long userId, PostTransactionRequest request);

        /// <returns>Transfer reference shared by both legs.</returns>
        long Transfer(long userId, TransferRequest request);

        void Reverse(long userId, long transactionId);
        Transaction GetById(long userId, long transactionId);
        PagedResult<Transaction> Search(long userId, TransactionFilter filter);
    }

    /// <summary>PKG_BUDGET</summary>
    public interface IBudgetRepository
    {
        /// <returns>Budget id (new or existing).</returns>
        long Set(long userId, SetBudgetRequest request);

        void Delete(long userId, long budgetId);
        IReadOnlyList<BudgetStatusItem> GetStatus(long userId, DateTime periodMonth);
    }

    /// <summary>PKG_SAVINGS_GOAL</summary>
    public interface ISavingsGoalRepository
    {
        long Create(long userId, CreateSavingsGoalRequest request);
        void AddContribution(long userId, long goalId, decimal amount);
        void Cancel(long userId, long goalId);
        IReadOnlyList<SavingsGoal> GetAll(long userId, GoalStatus? status = null);
    }

    /// <summary>PKG_REPORT</summary>
    public interface IReportRepository
    {
        IReadOnlyList<DashboardSummary> GetDashboard(long userId);
        IReadOnlyList<MonthlySummary> GetMonthlySummary(long userId, int year, string currencyCode = "TRY");

        IReadOnlyList<CategoryBreakdownItem> GetCategoryBreakdown(
            long userId, DateTime dateFrom, DateTime dateTo,
            CategoryType type = CategoryType.Expense, string currencyCode = "TRY");

        AccountStatement GetAccountStatement(long userId, long accountId, DateTime dateFrom, DateTime dateTo);
    }
}
