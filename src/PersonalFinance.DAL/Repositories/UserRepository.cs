using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;

namespace PersonalFinance.DAL.Repositories
{
    /// <summary>PKG_USER. Passwords are hashed by the business layer before they get here.</summary>
    internal sealed class UserRepository : RepositoryBase, IUserRepository
    {
        public UserRepository(IDbSession session) : base(session) { }

        public long Register(string email, string fullName, string passwordHash)
        {
            using (var cmd = Procedure("pkg_user.register_user"))
            {
                cmd.AddIn("p_email", email);
                cmd.AddIn("p_full_name", fullName);
                cmd.AddIn("p_password_hash", passwordHash);
                var id = cmd.AddOut("o_user_id", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return id.GetLong();
            }
        }

        public UserCredentials FindCredentials(string email)
        {
            using (var cmd = CursorFunction("pkg_user.get_credentials"))
            {
                cmd.AddIn("p_email", email);
                return QuerySingleOrDefault(cmd, r => new UserCredentials
                {
                    UserId = r.GetLong("USER_ID"),
                    Email = r.GetStringOrNull("EMAIL"),
                    FullName = r.GetStringOrNull("FULL_NAME"),
                    PasswordHash = r.GetStringOrNull("PASSWORD_HASH")
                });
            }
        }

        public void RecordLogin(long userId)
        {
            using (var cmd = Procedure("pkg_user.record_login"))
            {
                cmd.AddIn("p_user_id", userId);
                ExecuteNonQuery(cmd);
            }
        }

        public UserProfile GetById(long userId)
        {
            using (var cmd = CursorFunction("pkg_user.get_user"))
            {
                cmd.AddIn("p_user_id", userId);
                return QuerySingleOrDefault(cmd, r => new UserProfile
                {
                    UserId = r.GetLong("USER_ID"),
                    Email = r.GetStringOrNull("EMAIL"),
                    FullName = r.GetStringOrNull("FULL_NAME"),
                    CreatedAt = r.GetDate("CREATED_AT"),
                    LastLoginAt = r.GetNullableDate("LAST_LOGIN_AT")
                });
            }
        }
    }
}
