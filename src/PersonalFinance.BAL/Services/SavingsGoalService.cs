using System.Collections.Generic;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Services
{
    public sealed class SavingsGoalService : ServiceBase, ISavingsGoalService
    {
        public const int MaxNameLength = 100;

        /// <summary>A target date further away than this is almost certainly a typo.</summary>
        public const int MaxYearsAhead = 50;

        private readonly IClock _clock;

        public SavingsGoalService(IUnitOfWorkFactory unitOfWorkFactory, IClock clock)
            : base(unitOfWorkFactory)
        {
            _clock = clock;
        }

        public long Create(long userId, CreateSavingsGoalRequest request)
        {
            ValidateUser(userId);
            Required(request);

            var normalized = new CreateSavingsGoalRequest
            {
                GoalName = Guard.RequiredText(request.GoalName, "Goal name", MaxNameLength),
                TargetAmount = request.TargetAmount,
                TargetDate = request.TargetDate?.Date,
                InitialAmount = request.InitialAmount
            };

            Guard.PositiveAmount(normalized.TargetAmount, "Target amount");
            Guard.NonNegativeAmount(normalized.InitialAmount, "Initial amount");

            if (normalized.InitialAmount >= normalized.TargetAmount)
            {
                throw Guard.Invalid(ErrorCodes.InvalidAmount,
                    "Initial amount must be less than the target amount.");
            }

            if (normalized.TargetDate.HasValue)
            {
                var today = _clock.Today.Date;
                if (normalized.TargetDate.Value <= today)
                {
                    throw Guard.Invalid(ErrorCodes.InvalidArgument, "Target date must be in the future.");
                }

                if (normalized.TargetDate.Value > today.AddYears(MaxYearsAhead))
                {
                    throw Guard.Invalid(ErrorCodes.InvalidArgument,
                        "Target date cannot be more than " + MaxYearsAhead + " years ahead.");
                }
            }

            return Write(uow => uow.SavingsGoals.Create(userId, normalized));
        }

        public void AddContribution(long userId, long goalId, decimal amount)
        {
            ValidateUser(userId);
            Guard.Id(goalId, "Goal id");
            Guard.PositiveAmount(amount, "Contribution");
            Write(uow => uow.SavingsGoals.AddContribution(userId, goalId, amount));
        }

        public void Cancel(long userId, long goalId)
        {
            ValidateUser(userId);
            Guard.Id(goalId, "Goal id");
            Write(uow => uow.SavingsGoals.Cancel(userId, goalId));
        }

        public IReadOnlyList<SavingsGoal> GetAll(long userId, GoalStatus? status = null)
        {
            ValidateUser(userId);
            if (status.HasValue) Guard.DefinedEnum(status.Value, "Goal status");

            return Read(uow => uow.SavingsGoals.GetAll(userId, status));
        }
    }
}
