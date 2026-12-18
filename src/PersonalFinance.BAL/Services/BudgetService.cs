using System;
using System.Collections.Generic;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Services
{
    public sealed class BudgetService : ServiceBase, IBudgetService
    {
        /// <summary>Budgets can be planned up to this many months ahead.</summary>
        public const int MaxMonthsAhead = 12;

        private readonly IClock _clock;

        public BudgetService(IUnitOfWorkFactory unitOfWorkFactory, IClock clock)
            : base(unitOfWorkFactory)
        {
            _clock = clock;
        }

        public long Set(long userId, SetBudgetRequest request)
        {
            ValidateUser(userId);
            Required(request);
            Guard.Id(request.CategoryId, "Category id");
            Guard.PositiveAmount(request.LimitAmount, "Budget limit");

            var period = FirstDayOfMonth(request.PeriodMonth);
            var lastAllowed = FirstDayOfMonth(_clock.Today).AddMonths(MaxMonthsAhead);
            if (period > lastAllowed)
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument,
                    "Budgets can be planned at most " + MaxMonthsAhead + " months ahead.");
            }

            var normalized = new SetBudgetRequest
            {
                CategoryId = request.CategoryId,
                PeriodMonth = period,
                LimitAmount = request.LimitAmount
            };

            return Write(uow => uow.Budgets.Set(userId, normalized));
        }

        public void Delete(long userId, long budgetId)
        {
            ValidateUser(userId);
            Guard.Id(budgetId, "Budget id");
            Write(uow => uow.Budgets.Delete(userId, budgetId));
        }

        public IReadOnlyList<BudgetStatusItem> GetStatus(long userId, DateTime periodMonth)
        {
            ValidateUser(userId);
            var period = FirstDayOfMonth(periodMonth);
            return Read(uow => uow.Budgets.GetStatus(userId, period));
        }

        internal static DateTime FirstDayOfMonth(DateTime date)
        {
            return new DateTime(date.Year, date.Month, 1);
        }
    }
}
