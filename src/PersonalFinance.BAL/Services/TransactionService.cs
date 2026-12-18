using System.Globalization;
using System.Linq;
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
    public sealed class TransactionService : ServiceBase, ITransactionService
    {
        public const int MaxDescriptionLength = 250;
        public const int MaxSearchLength = 100;
        public const int MaxPageSize = 100;

        private readonly IClock _clock;

        public TransactionService(IUnitOfWorkFactory unitOfWorkFactory, IClock clock)
            : base(unitOfWorkFactory)
        {
            _clock = clock;
        }

        public PostTransactionResult Post(long userId, PostTransactionRequest request)
        {
            ValidateUser(userId);
            Required(request);

            if (request.TransactionType != TransactionType.Income && request.TransactionType != TransactionType.Expense)
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument,
                    "Transaction type must be Income or Expense. Use Transfer to move money between accounts.");
            }

            Guard.Id(request.AccountId, "Account id");
            Guard.OptionalId(request.CategoryId, "Category id");
            Guard.PositiveAmount(request.Amount, "Amount");
            Guard.NotInFuture(request.TransactionDate, _clock.Today, "Transaction date");

            var normalized = new PostTransactionRequest
            {
                AccountId = request.AccountId,
                CategoryId = request.CategoryId,
                TransactionType = request.TransactionType,
                Amount = request.Amount,
                TransactionDate = request.TransactionDate.Date,
                Description = Guard.OptionalText(request.Description, "Description", MaxDescriptionLength)
            };

            return Write(uow =>
            {
                var result = new PostTransactionResult
                {
                    TransactionId = uow.Transactions.Post(userId, normalized)
                };

                if (normalized.TransactionType == TransactionType.Expense && normalized.CategoryId.HasValue)
                {
                    // Same unit of work: the status already includes the expense just posted.
                    result.BudgetAlert = CheckBudget(uow, userId, normalized.CategoryId.Value, normalized.TransactionDate);
                }

                return result;
            });
        }

        public long Transfer(long userId, TransferRequest request)
        {
            ValidateUser(userId);
            Required(request);
            Guard.Id(request.FromAccountId, "Source account id");
            Guard.Id(request.ToAccountId, "Target account id");

            if (request.FromAccountId == request.ToAccountId)
            {
                throw Guard.Invalid(ErrorCodes.SameAccountTransfer, "Source and target accounts must be different.");
            }

            Guard.PositiveAmount(request.Amount, "Amount");
            Guard.NotInFuture(request.TransactionDate, _clock.Today, "Transaction date");

            var normalized = new TransferRequest
            {
                FromAccountId = request.FromAccountId,
                ToAccountId = request.ToAccountId,
                Amount = request.Amount,
                TransactionDate = request.TransactionDate.Date,
                Description = Guard.OptionalText(request.Description, "Description", MaxDescriptionLength)
            };

            return Write(uow => uow.Transactions.Transfer(userId, normalized));
        }

        public void Reverse(long userId, long transactionId)
        {
            ValidateUser(userId);
            Guard.Id(transactionId, "Transaction id");
            Write(uow => uow.Transactions.Reverse(userId, transactionId));
        }

        public Transaction GetById(long userId, long transactionId)
        {
            ValidateUser(userId);
            Guard.Id(transactionId, "Transaction id");

            var transaction = Read(uow => uow.Transactions.GetById(userId, transactionId));
            if (transaction == null)
            {
                throw new NotFoundException(ErrorCodes.TransactionNotFound,
                    "Transaction " + transactionId + " was not found.");
            }

            return transaction;
        }

        public PagedResult<Transaction> Search(long userId, TransactionFilter filter)
        {
            ValidateUser(userId);
            filter = filter ?? new TransactionFilter();

            Guard.OptionalId(filter.AccountId, "Account id");
            Guard.OptionalId(filter.CategoryId, "Category id");
            if (filter.TransactionType.HasValue) Guard.DefinedEnum(filter.TransactionType.Value, "Transaction type");
            if (filter.Status.HasValue) Guard.DefinedEnum(filter.Status.Value, "Status");
            Guard.DateRange(filter.DateFrom, filter.DateTo);
            Guard.Range(filter.Page, 1, int.MaxValue, "Page");
            Guard.Range(filter.PageSize, 1, MaxPageSize, "Page size");

            var normalized = new TransactionFilter
            {
                AccountId = filter.AccountId,
                CategoryId = filter.CategoryId,
                TransactionType = filter.TransactionType,
                Status = filter.Status,
                DateFrom = filter.DateFrom?.Date,
                DateTo = filter.DateTo?.Date,
                Search = Guard.OptionalText(filter.Search, "Search text", MaxSearchLength),
                Page = filter.Page,
                PageSize = filter.PageSize
            };

            return Read(uow => uow.Transactions.Search(userId, normalized));
        }

        private static BudgetAlert CheckBudget(IUnitOfWork uow, long userId, long categoryId, System.DateTime date)
        {
            var budget = uow.Budgets.GetStatus(userId, date).FirstOrDefault(b => b.CategoryId == categoryId);
            if (budget == null || budget.Status == BudgetStatus.Ok)
            {
                return null;
            }

            var culture = CultureInfo.InvariantCulture;
            var message = budget.Status == BudgetStatus.Exceeded
                ? string.Format(culture, "The {0} budget is exceeded by {1:N2} ({2:N2} spent of {3:N2}).",
                    budget.CategoryName, budget.SpentAmount - budget.LimitAmount, budget.SpentAmount, budget.LimitAmount)
                : string.Format(culture, "The {0} budget is {1:0.#}% used ({2:N2} spent of {3:N2}).",
                    budget.CategoryName, budget.UsagePercent, budget.SpentAmount, budget.LimitAmount);

            return new BudgetAlert
            {
                BudgetId = budget.BudgetId,
                CategoryId = budget.CategoryId,
                CategoryName = budget.CategoryName,
                Status = budget.Status,
                LimitAmount = budget.LimitAmount,
                SpentAmount = budget.SpentAmount,
                UsagePercent = budget.UsagePercent,
                Message = message
            };
        }
    }
}
