using System;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;

namespace PersonalFinance.DAL.Repositories
{
    /// <summary>
    /// Simple lookups on USERS. There is no PL/SQL package for users yet;
    /// a single parameterized SELECT is enough until authentication (JWT) is added.
    /// </summary>
    internal sealed class UserRepository : RepositoryBase, IUserRepository
    {
        public UserRepository(IDbSession session) : base(session) { }

        public long? FindIdByEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;

            using (var cmd = Text("SELECT user_id FROM users WHERE UPPER(email) = UPPER(:email)"))
            {
                cmd.AddIn("email", email.Trim());
                var result = Execute(() => cmd.ExecuteScalar());
                return result == null || result == DBNull.Value ? (long?)null : Convert.ToInt64(result);
            }
        }
    }
}
