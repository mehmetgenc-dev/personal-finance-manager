using System;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.DAL.Repositories;

namespace PersonalFinance.DAL.Infrastructure
{
    /// <summary>Connection + transaction shared by the repositories of one unit of work.</summary>
    internal interface IDbSession
    {
        OracleConnection Connection { get; }
    }

    /// <summary>
    /// One database connection and one transaction for a business operation.
    /// The PL/SQL packages never COMMIT, so nothing is saved until <see cref="Commit"/> is called.
    /// Disposing without committing rolls everything back.
    /// </summary>
    /// <example>
    /// using (var uow = factory.Create())
    /// {
    ///     var id = uow.Transactions.Post(userId, request);
    ///     uow.Commit();
    /// }
    /// </example>
    public sealed class OracleUnitOfWork : IUnitOfWork, IDbSession
    {
        private readonly OracleConnection _connection;
        private OracleTransaction _transaction;
        private bool _disposed;

        private IAccountRepository _accounts;
        private ICategoryRepository _categories;
        private ITransactionRepository _transactions;
        private IBudgetRepository _budgets;
        private ISavingsGoalRepository _savingsGoals;
        private IReportRepository _reports;
        private IUserRepository _users;

        public OracleUnitOfWork(IConnectionFactory connectionFactory)
        {
            if (connectionFactory == null) throw new ArgumentNullException(nameof(connectionFactory));

            _connection = connectionFactory.CreateOpenConnection();
            try
            {
                _transaction = _connection.BeginTransaction(IsolationLevel.ReadCommitted);
            }
            catch (OracleException ex)
            {
                _connection.Dispose();
                throw OracleErrorTranslator.Translate(ex);
            }
        }

        OracleConnection IDbSession.Connection
        {
            get
            {
                ThrowIfDisposed();
                return _connection;
            }
        }

        public IAccountRepository Accounts => _accounts ?? (_accounts = new AccountRepository(this));
        public ICategoryRepository Categories => _categories ?? (_categories = new CategoryRepository(this));
        public ITransactionRepository Transactions => _transactions ?? (_transactions = new TransactionRepository(this));
        public IBudgetRepository Budgets => _budgets ?? (_budgets = new BudgetRepository(this));
        public ISavingsGoalRepository SavingsGoals => _savingsGoals ?? (_savingsGoals = new SavingsGoalRepository(this));
        public IReportRepository Reports => _reports ?? (_reports = new ReportRepository(this));
        public IUserRepository Users => _users ?? (_users = new UserRepository(this));

        public void Commit()
        {
            ThrowIfDisposed();
            if (_transaction == null)
            {
                throw new InvalidOperationException("The unit of work has already been completed.");
            }

            try
            {
                _transaction.Commit();
            }
            catch (OracleException ex)
            {
                throw OracleErrorTranslator.Translate(ex);
            }
            finally
            {
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public void Rollback()
        {
            ThrowIfDisposed();
            if (_transaction == null) return;

            try
            {
                _transaction.Rollback();
            }
            finally
            {
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            try
            {
                if (_transaction != null)
                {
                    _transaction.Rollback();
                    _transaction.Dispose();
                    _transaction = null;
                }
            }
            catch (OracleException)
            {
                // Connection may already be broken; closing it rolls back anyway.
            }
            finally
            {
                _connection.Dispose();
                _disposed = true;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(OracleUnitOfWork));
        }
    }

    public sealed class OracleUnitOfWorkFactory : IUnitOfWorkFactory
    {
        private readonly IConnectionFactory _connectionFactory;

        public OracleUnitOfWorkFactory(IConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        public IUnitOfWork Create() => new OracleUnitOfWork(_connectionFactory);
    }
}
