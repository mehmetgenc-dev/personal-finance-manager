using System;
using System.Collections.Generic;
using System.Linq;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;

namespace PersonalFinance.DAL.Repositories
{
    internal sealed class ReportRepository : RepositoryBase, IReportRepository
    {
        public ReportRepository(IDbSession session) : base(session) { }

        public IReadOnlyList<DashboardSummary> GetDashboard(long userId)
        {
            using (var cmd = CursorFunction("pkg_report.get_dashboard"))
            {
                cmd.AddIn("p_user_id", userId);
                return QueryList(cmd, r => new DashboardSummary
                {
                    CurrencyCode = r.GetStringOrNull("CURRENCY_CODE"),
                    AccountCount = r.GetInt("ACCOUNT_COUNT"),
                    TotalAssets = r.GetDecimal("TOTAL_ASSETS"),
                    TotalDebt = r.GetDecimal("TOTAL_DEBT"),
                    NetWorth = r.GetDecimal("NET_WORTH"),
                    MonthIncome = r.GetDecimal("MONTH_INCOME"),
                    MonthExpense = r.GetDecimal("MONTH_EXPENSE")
                });
            }
        }

        public IReadOnlyList<MonthlySummary> GetMonthlySummary(long userId, int year, string currencyCode = "TRY")
        {
            using (var cmd = CursorFunction("pkg_report.get_monthly_summary"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_year", year);
                cmd.AddIn("p_currency_code", currencyCode);
                return QueryList(cmd, r => new MonthlySummary
                {
                    MonthStart = r.GetDate("MONTH_START"),
                    MonthLabel = r.GetStringOrNull("MONTH_LABEL"),
                    Income = r.GetDecimal("INCOME"),
                    Expense = r.GetDecimal("EXPENSE"),
                    Net = r.GetDecimal("NET"),
                    SavingsRatePercent = r.GetNullableDecimal("SAVINGS_RATE_PCT")
                });
            }
        }

        public IReadOnlyList<CategoryBreakdownItem> GetCategoryBreakdown(
            long userId, DateTime dateFrom, DateTime dateTo,
            CategoryType type = CategoryType.Expense, string currencyCode = "TRY")
        {
            using (var cmd = CursorFunction("pkg_report.get_category_breakdown"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_date_from", dateFrom);
                cmd.AddIn("p_date_to", dateTo);
                cmd.AddIn("p_txn_type", DbEnum.ToDb(type));   // INCOME / EXPENSE
                cmd.AddIn("p_currency_code", currencyCode);
                return QueryList(cmd, r => new CategoryBreakdownItem
                {
                    CategoryId = r.GetNullableLong("CATEGORY_ID"),
                    CategoryName = r.GetStringOrNull("CATEGORY_NAME"),
                    TransactionCount = r.GetInt("TXN_COUNT"),
                    TotalAmount = r.GetDecimal("TOTAL_AMOUNT"),
                    SharePercent = r.GetDecimal("SHARE_PCT")
                });
            }
        }

        public AccountStatement GetAccountStatement(long userId, long accountId, DateTime dateFrom, DateTime dateTo)
        {
            using (var cmd = Procedure("pkg_report.get_account_statement"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_id", accountId);
                cmd.AddIn("p_date_from", dateFrom);
                cmd.AddIn("p_date_to", dateTo);
                var opening = cmd.AddOut("o_opening_balance", OracleDbType.Decimal);
                var lines = cmd.AddOut("o_lines", OracleDbType.RefCursor);

                var rows = ReadCursor(cmd, lines, r => new StatementLine
                {
                    TransactionId = r.GetLong("TRANSACTION_ID"),
                    TransactionDate = r.GetDate("TXN_DATE"),
                    TransactionType = r.GetEnum<TransactionType>("TXN_TYPE"),
                    CategoryName = r.GetStringOrNull("CATEGORY_NAME"),
                    Description = r.GetStringOrNull("DESCRIPTION"),
                    SignedAmount = r.GetDecimal("SIGNED_AMOUNT"),
                    RunningBalance = r.GetDecimal("RUNNING_BALANCE")
                });

                var openingBalance = opening.GetDecimal();

                return new AccountStatement
                {
                    AccountId = accountId,
                    DateFrom = dateFrom.Date,
                    DateTo = dateTo.Date,
                    OpeningBalance = openingBalance,
                    ClosingBalance = rows.Count > 0 ? rows.Last().RunningBalance : openingBalance,
                    Lines = rows
                };
            }
        }
    }
}
