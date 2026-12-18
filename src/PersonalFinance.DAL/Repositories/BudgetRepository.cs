using System;
using System.Collections.Generic;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.Repositories
{
    internal sealed class BudgetRepository : RepositoryBase, IBudgetRepository
    {
        public BudgetRepository(IDbSession session) : base(session) { }

        public long Set(long userId, SetBudgetRequest request)
        {
            using (var cmd = Procedure("pkg_budget.set_budget"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_category_id", request.CategoryId);
                cmd.AddIn("p_period_month", request.PeriodMonth);
                cmd.AddIn("p_limit_amount", request.LimitAmount);
                var id = cmd.AddOut("o_budget_id", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return id.GetLong();
            }
        }

        public void Delete(long userId, long budgetId)
        {
            using (var cmd = Procedure("pkg_budget.delete_budget"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_budget_id", budgetId);
                ExecuteNonQuery(cmd);
            }
        }

        public IReadOnlyList<BudgetStatusItem> GetStatus(long userId, DateTime periodMonth)
        {
            using (var cmd = CursorFunction("pkg_budget.get_budget_status"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_period_month", periodMonth);
                return QueryList(cmd, r => new BudgetStatusItem
                {
                    BudgetId = r.GetLong("BUDGET_ID"),
                    CategoryId = r.GetLong("CATEGORY_ID"),
                    CategoryName = r.GetStringOrNull("CATEGORY_NAME"),
                    PeriodMonth = r.GetDate("PERIOD_MONTH"),
                    LimitAmount = r.GetDecimal("LIMIT_AMOUNT"),
                    SpentAmount = r.GetDecimal("SPENT_AMOUNT"),
                    RemainingAmount = r.GetDecimal("REMAINING_AMOUNT"),
                    UsagePercent = r.GetDecimal("USAGE_PCT"),
                    Status = r.GetEnum<BudgetStatus>("BUDGET_STATUS")
                });
            }
        }
    }
}
