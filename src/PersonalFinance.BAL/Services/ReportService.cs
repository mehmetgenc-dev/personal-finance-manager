using System;
using System.Collections.Generic;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;

namespace PersonalFinance.BAL.Services
{
    public sealed class ReportService : ServiceBase, IReportService
    {
        public const int MinYear = 2000;

        /// <summary>Longest period a single report may cover, to keep queries cheap.</summary>
        public const int MaxRangeDays = 366 * 5;

        private readonly IClock _clock;

        public ReportService(IUnitOfWorkFactory unitOfWorkFactory, IClock clock)
            : base(unitOfWorkFactory)
        {
            _clock = clock;
        }

        public IReadOnlyList<DashboardSummary> GetDashboard(long userId)
        {
            ValidateUser(userId);
            return Read(uow => uow.Reports.GetDashboard(userId));
        }

        public IReadOnlyList<MonthlySummary> GetMonthlySummary(long userId, int year, string currencyCode = "TRY")
        {
            ValidateUser(userId);
            Guard.Range(year, MinYear, _clock.Today.Year + 1, "Year");
            var currency = Guard.Currency(currencyCode);

            return Read(uow => uow.Reports.GetMonthlySummary(userId, year, currency));
        }

        public IReadOnlyList<CategoryBreakdownItem> GetCategoryBreakdown(
            long userId, DateTime dateFrom, DateTime dateTo,
            CategoryType type = CategoryType.Expense, string currencyCode = "TRY")
        {
            ValidateUser(userId);
            Guard.DefinedEnum(type, "Category type");
            ValidateRange(dateFrom, dateTo);
            var currency = Guard.Currency(currencyCode);

            return Read(uow => uow.Reports.GetCategoryBreakdown(userId, dateFrom.Date, dateTo.Date, type, currency));
        }

        public AccountStatement GetAccountStatement(long userId, long accountId, DateTime dateFrom, DateTime dateTo)
        {
            ValidateUser(userId);
            Guard.Id(accountId, "Account id");
            ValidateRange(dateFrom, dateTo);

            return Read(uow => uow.Reports.GetAccountStatement(userId, accountId, dateFrom.Date, dateTo.Date));
        }

        private static void ValidateRange(DateTime dateFrom, DateTime dateTo)
        {
            Guard.DateRange(dateFrom, dateTo);

            if ((dateTo.Date - dateFrom.Date).TotalDays > MaxRangeDays)
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument,
                    "A report can cover at most " + MaxRangeDays + " days.");
            }
        }
    }
}
