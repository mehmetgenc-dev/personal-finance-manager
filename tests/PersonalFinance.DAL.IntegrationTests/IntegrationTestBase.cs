using System;
using System.Linq;
using NUnit.Framework;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;

namespace PersonalFinance.DAL.IntegrationTests
{
    /// <summary>
    /// Runs against the real Oracle database (docker compose) with the demo seed data.
    /// Every test gets its own unit of work that is rolled back in TearDown,
    /// so tests never leave data behind.
    ///
    /// Set the connection string before running:
    ///   PowerShell: $env:PFM_DB_CONNECTION = "User Id=FINANCE_APP;Password=...;Data Source=localhost:1521/FREEPDB1"
    ///   or copy tests/integration.runsettings.example to tests/integration.runsettings
    /// </summary>
    [Category("Integration")]
    public abstract class IntegrationTestBase
    {
        public const string ConnectionVariable = "PFM_DB_CONNECTION";
        public const string DemoEmail = "demo@example.com";

        protected IUnitOfWork Uow { get; private set; }
        protected long DemoUserId { get; private set; }

        private static string ConnectionString => Environment.GetEnvironmentVariable(ConnectionVariable);

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                Assert.Ignore("Integration tests skipped: environment variable " + ConnectionVariable + " is not set.");
            }

            using (var connection = new OracleConnection(ConnectionString))
            using (var cmd = connection.CreateCommand())
            {
                connection.Open();
                cmd.CommandText = "SELECT user_id FROM users WHERE email = :email";
                cmd.Parameters.Add("email", OracleDbType.Varchar2).Value = DemoEmail;

                var result = cmd.ExecuteScalar();
                if (result == null)
                {
                    Assert.Fail("Demo user not found. Run database/install.sql first.");
                }

                DemoUserId = Convert.ToInt64(result);
            }
        }

        [SetUp]
        public void SetUp()
        {
            var factory = new OracleUnitOfWorkFactory(new OracleConnectionFactory(ConnectionString));
            Uow = factory.Create();
        }

        [TearDown]
        public void TearDown()
        {
            // No Commit -> everything done in the test is rolled back
            Uow?.Dispose();
        }

        protected Account AccountByName(string name)
        {
            return Uow.Accounts.GetAll(DemoUserId).Single(a => a.AccountName == name);
        }

        protected decimal BalanceOf(long accountId)
        {
            return Uow.Accounts.GetById(DemoUserId, accountId).Balance;
        }
    }
}
