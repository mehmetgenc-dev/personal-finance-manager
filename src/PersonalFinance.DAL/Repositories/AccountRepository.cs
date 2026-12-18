using System.Collections.Generic;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.Repositories
{
    internal sealed class AccountRepository : RepositoryBase, IAccountRepository
    {
        public AccountRepository(IDbSession session) : base(session) { }

        public long Create(long userId, CreateAccountRequest request)
        {
            using (var cmd = Procedure("pkg_account.create_account"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_name", request.AccountName);
                cmd.AddIn("p_account_type", DbEnum.ToDb(request.AccountType));
                cmd.AddIn("p_currency_code", request.CurrencyCode);
                cmd.AddIn("p_opening_balance", request.OpeningBalance);
                cmd.AddIn("p_credit_limit", request.CreditLimit);
                cmd.AddIn("p_opening_date", request.OpeningDate);
                var id = cmd.AddOut("o_account_id", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return id.GetLong();
            }
        }

        public void Update(long userId, long accountId, UpdateAccountRequest request)
        {
            using (var cmd = Procedure("pkg_account.update_account"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_id", accountId);
                cmd.AddIn("p_account_name", request.AccountName);
                cmd.AddIn("p_credit_limit", request.CreditLimit);
                ExecuteNonQuery(cmd);
            }
        }

        public void Close(long userId, long accountId)
        {
            using (var cmd = Procedure("pkg_account.close_account"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_id", accountId);
                ExecuteNonQuery(cmd);
            }
        }

        public IReadOnlyList<Account> GetAll(long userId, bool includeInactive = false)
        {
            using (var cmd = CursorFunction("pkg_account.get_accounts"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_include_inactive", includeInactive ? "Y" : "N");
                return QueryList(cmd, Map);
            }
        }

        public Account GetById(long userId, long accountId)
        {
            using (var cmd = CursorFunction("pkg_account.get_account"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_id", accountId);
                return QuerySingleOrDefault(cmd, Map);
            }
        }

        private static Account Map(OracleDataReader r)
        {
            return new Account
            {
                AccountId = r.GetLong("ACCOUNT_ID"),
                AccountName = r.GetStringOrNull("ACCOUNT_NAME"),
                AccountType = r.GetEnum<AccountType>("ACCOUNT_TYPE"),
                CurrencyCode = r.GetStringOrNull("CURRENCY_CODE"),
                Balance = r.GetDecimal("BALANCE"),
                CreditLimit = r.GetNullableDecimal("CREDIT_LIMIT"),
                AvailableBalance = r.GetDecimal("AVAILABLE_BALANCE"),
                IsActive = r.GetYesNo("IS_ACTIVE"),
                CreatedAt = r.GetDate("CREATED_AT")
            };
        }
    }
}
