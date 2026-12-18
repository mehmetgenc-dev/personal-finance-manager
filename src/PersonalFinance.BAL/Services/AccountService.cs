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
    public sealed class AccountService : ServiceBase, IAccountService
    {
        public const int MaxNameLength = 100;

        private readonly IClock _clock;

        public AccountService(IUnitOfWorkFactory unitOfWorkFactory, IClock clock)
            : base(unitOfWorkFactory)
        {
            _clock = clock;
        }

        public long Create(long userId, CreateAccountRequest request)
        {
            ValidateUser(userId);
            Required(request);
            Guard.DefinedEnum(request.AccountType, "Account type");

            var normalized = new CreateAccountRequest
            {
                AccountName = Guard.RequiredText(request.AccountName, "Account name", MaxNameLength),
                AccountType = request.AccountType,
                CurrencyCode = Guard.Currency(request.CurrencyCode),
                OpeningBalance = request.OpeningBalance,
                CreditLimit = request.CreditLimit,
                OpeningDate = request.OpeningDate?.Date
            };

            Guard.NonNegativeAmount(normalized.OpeningBalance, "Opening balance");

            if (normalized.OpeningDate.HasValue)
            {
                Guard.NotInFuture(normalized.OpeningDate.Value, _clock.Today, "Opening date");
            }

            if (normalized.AccountType == AccountType.CreditCard)
            {
                if (!normalized.CreditLimit.HasValue)
                {
                    throw Guard.Invalid(ErrorCodes.InvalidArgument, "Credit cards require a credit limit.");
                }

                Guard.PositiveAmount(normalized.CreditLimit.Value, "Credit limit");

                if (normalized.OpeningBalance != 0)
                {
                    throw Guard.Invalid(ErrorCodes.InvalidArgument,
                        "Credit cards start with a zero balance. Post existing spending as expenses.");
                }
            }
            else if (normalized.CreditLimit.HasValue)
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument, "Only credit cards can have a credit limit.");
            }

            return Write(uow => uow.Accounts.Create(userId, normalized));
        }

        public void Update(long userId, long accountId, UpdateAccountRequest request)
        {
            ValidateUser(userId);
            Guard.Id(accountId, "Account id");
            Required(request);

            var normalized = new UpdateAccountRequest
            {
                AccountName = Guard.RequiredText(request.AccountName, "Account name", MaxNameLength),
                CreditLimit = request.CreditLimit
            };

            if (normalized.CreditLimit.HasValue)
            {
                Guard.PositiveAmount(normalized.CreditLimit.Value, "Credit limit");
            }

            Write(uow =>
            {
                var account = FindAccount(uow, userId, accountId);

                if (normalized.CreditLimit.HasValue && account.AccountType != AccountType.CreditCard)
                {
                    throw Guard.Invalid(ErrorCodes.InvalidArgument, "Only credit cards can have a credit limit.");
                }

                uow.Accounts.Update(userId, accountId, normalized);
            });
        }

        public void Close(long userId, long accountId)
        {
            ValidateUser(userId);
            Guard.Id(accountId, "Account id");

            Write(uow => uow.Accounts.Close(userId, accountId));
        }

        public IReadOnlyList<Account> GetAll(long userId, bool includeInactive = false)
        {
            ValidateUser(userId);
            return Read(uow => uow.Accounts.GetAll(userId, includeInactive));
        }

        public Account GetById(long userId, long accountId)
        {
            ValidateUser(userId);
            Guard.Id(accountId, "Account id");
            return Read(uow => FindAccount(uow, userId, accountId));
        }

        private static Account FindAccount(IUnitOfWork uow, long userId, long accountId)
        {
            var account = uow.Accounts.GetById(userId, accountId);
            if (account == null)
            {
                throw new NotFoundException(ErrorCodes.AccountNotFound,
                    "Account " + accountId + " was not found.");
            }

            return account;
        }
    }
}
