using System.Collections.Generic;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.Repositories
{
    internal sealed class SavingsGoalRepository : RepositoryBase, ISavingsGoalRepository
    {
        public SavingsGoalRepository(IDbSession session) : base(session) { }

        public long Create(long userId, CreateSavingsGoalRequest request)
        {
            using (var cmd = Procedure("pkg_savings_goal.create_goal"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_goal_name", request.GoalName);
                cmd.AddIn("p_target_amount", request.TargetAmount);
                cmd.AddIn("p_target_date", request.TargetDate);
                cmd.AddIn("p_initial_amount", request.InitialAmount);
                var id = cmd.AddOut("o_goal_id", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return id.GetLong();
            }
        }

        public void AddContribution(long userId, long goalId, decimal amount)
        {
            using (var cmd = Procedure("pkg_savings_goal.add_contribution"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_goal_id", goalId);
                cmd.AddIn("p_amount", amount);
                ExecuteNonQuery(cmd);
            }
        }

        public void Cancel(long userId, long goalId)
        {
            using (var cmd = Procedure("pkg_savings_goal.cancel_goal"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_goal_id", goalId);
                ExecuteNonQuery(cmd);
            }
        }

        public IReadOnlyList<SavingsGoal> GetAll(long userId, GoalStatus? status = null)
        {
            using (var cmd = CursorFunction("pkg_savings_goal.get_goals"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_status", DbEnum.ToDb(status));
                return QueryList(cmd, r => new SavingsGoal
                {
                    GoalId = r.GetLong("GOAL_ID"),
                    GoalName = r.GetStringOrNull("GOAL_NAME"),
                    TargetAmount = r.GetDecimal("TARGET_AMOUNT"),
                    CurrentAmount = r.GetDecimal("CURRENT_AMOUNT"),
                    RemainingAmount = r.GetDecimal("REMAINING_AMOUNT"),
                    ProgressPercent = r.GetDecimal("PROGRESS_PCT"),
                    TargetDate = r.GetNullableDate("TARGET_DATE"),
                    MonthsLeft = r.GetNullableInt("MONTHS_LEFT"),
                    MonthlyNeeded = r.GetNullableDecimal("MONTHLY_NEEDED"),
                    Status = r.GetEnum<GoalStatus>("STATUS"),
                    CreatedAt = r.GetDate("CREATED_AT")
                });
            }
        }
    }
}
