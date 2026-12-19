using System;
using Moq;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;

namespace PersonalFinance.BAL.Tests
{
    /// <summary>A clock frozen at a known date.</summary>
    internal sealed class FixedClock : IClock
    {
        public FixedClock(DateTime today)
        {
            Today = today.Date;
        }

        public DateTime Today { get; }
    }

    /// <summary>
    /// A mocked unit of work with one mock per repository.
    /// Strict-ish checks such as "was Commit called?" go through <see cref="Uow"/>.
    /// </summary>
    internal sealed class FakeUnitOfWork
    {
        public FakeUnitOfWork()
        {
            Uow.SetupGet(u => u.Accounts).Returns(Accounts.Object);
            Uow.SetupGet(u => u.Categories).Returns(Categories.Object);
            Uow.SetupGet(u => u.Transactions).Returns(Transactions.Object);
            Uow.SetupGet(u => u.Budgets).Returns(Budgets.Object);
            Uow.SetupGet(u => u.SavingsGoals).Returns(SavingsGoals.Object);
            Uow.SetupGet(u => u.Reports).Returns(Reports.Object);
            Uow.SetupGet(u => u.Users).Returns(Users.Object);

            Factory.Setup(f => f.Create()).Returns(Uow.Object);
        }

        public Mock<IUnitOfWorkFactory> Factory { get; } = new Mock<IUnitOfWorkFactory>();
        public Mock<IUnitOfWork> Uow { get; } = new Mock<IUnitOfWork>();

        public Mock<IAccountRepository> Accounts { get; } = new Mock<IAccountRepository>();
        public Mock<ICategoryRepository> Categories { get; } = new Mock<ICategoryRepository>();
        public Mock<ITransactionRepository> Transactions { get; } = new Mock<ITransactionRepository>();
        public Mock<IBudgetRepository> Budgets { get; } = new Mock<IBudgetRepository>();
        public Mock<ISavingsGoalRepository> SavingsGoals { get; } = new Mock<ISavingsGoalRepository>();
        public Mock<IReportRepository> Reports { get; } = new Mock<IReportRepository>();
        public Mock<IUserRepository> Users { get; } = new Mock<IUserRepository>();

        public void VerifyCommitted()
        {
            Uow.Verify(u => u.Commit(), Times.Once);
            Uow.Verify(u => u.Dispose(), Times.Once);
        }

        /// <summary>No unit of work was even opened: validation stopped the call early.</summary>
        public void VerifyDatabaseNotTouched()
        {
            Factory.Verify(f => f.Create(), Times.Never);
        }

        public void VerifyNotCommitted()
        {
            Uow.Verify(u => u.Commit(), Times.Never);
        }
    }

    internal static class TestData
    {
        public const long UserId = 1;
        public static readonly DateTime Today = new DateTime(2026, 6, 15);
    }
}
