using System;

namespace PersonalFinance.Entities.Exceptions
{
    /// <summary>Machine-readable error codes returned to API clients.</summary>
    public static class ErrorCodes
    {
        public const string AccountNotFound = "ACCOUNT_NOT_FOUND";
        public const string AccountInactive = "ACCOUNT_INACTIVE";
        public const string InsufficientFunds = "INSUFFICIENT_FUNDS";
        public const string InvalidAmount = "INVALID_AMOUNT";
        public const string CurrencyMismatch = "CURRENCY_MISMATCH";
        public const string SameAccountTransfer = "SAME_ACCOUNT_TRANSFER";
        public const string InvalidCategory = "INVALID_CATEGORY";
        public const string DuplicateName = "DUPLICATE_NAME";
        public const string TransactionNotFound = "TRANSACTION_NOT_FOUND";
        public const string AlreadyReversed = "ALREADY_REVERSED";
        public const string BalanceNotZero = "BALANCE_NOT_ZERO";
        public const string InvalidArgument = "INVALID_ARGUMENT";
        public const string BudgetNotFound = "BUDGET_NOT_FOUND";
        public const string GoalNotFound = "GOAL_NOT_FOUND";
        public const string GoalNotActive = "GOAL_NOT_ACTIVE";
        public const string EmailAlreadyRegistered = "EMAIL_ALREADY_REGISTERED";
        public const string UserNotFound = "USER_NOT_FOUND";

        public const string DuplicateValue = "DUPLICATE_VALUE";
        public const string ConstraintViolation = "CONSTRAINT_VIOLATION";
        public const string ReferenceNotFound = "REFERENCE_NOT_FOUND";
        public const string ReferenceInUse = "REFERENCE_IN_USE";
        public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
        public const string DatabaseUnavailable = "DATABASE_UNAVAILABLE";
        public const string DatabaseError = "DATABASE_ERROR";

        public const string Unauthorized = "UNAUTHORIZED";
        public const string InvalidCredentials = "INVALID_CREDENTIALS";
        public const string InvalidToken = "INVALID_TOKEN";
        public const string TokenExpired = "TOKEN_EXPIRED";
        public const string WeakPassword = "WEAK_PASSWORD";
        public const string InvalidRequest = "INVALID_REQUEST";
        public const string InternalError = "INTERNAL_ERROR";
        public const string RouteNotFound = "ROUTE_NOT_FOUND";
    }


    /// <summary>Base class for all expected application errors.</summary>
    public abstract class PersonalFinanceException : Exception
    {
        protected PersonalFinanceException(string errorCode, string message, Exception innerException)
            : base(message, innerException)
        {
            ErrorCode = errorCode;
        }

        public string ErrorCode { get; }
    }

    /// <summary>The requested record does not exist (or belongs to another user). HTTP 404.</summary>
    public class NotFoundException : PersonalFinanceException
    {
        public NotFoundException(string errorCode, string message, Exception innerException = null)
            : base(errorCode, message, innerException) { }
    }

    /// <summary>The caller could not be identified. HTTP 401.</summary>
    public class UnauthorizedException : PersonalFinanceException
    {
        public UnauthorizedException(string message, Exception innerException = null)
            : base(ErrorCodes.Unauthorized, message, innerException) { }

        public UnauthorizedException(string errorCode, string message, Exception innerException = null)
            : base(errorCode, message, innerException) { }
    }

    /// <summary>The input is invalid. HTTP 400.</summary>
    public class ValidationException : PersonalFinanceException
    {
        public ValidationException(string errorCode, string message, Exception innerException = null)
            : base(errorCode, message, innerException) { }
    }

    /// <summary>The request clashes with existing data (e.g. duplicate name). HTTP 409.</summary>
    public class ConflictException : PersonalFinanceException
    {
        public ConflictException(string errorCode, string message, Exception innerException = null)
            : base(errorCode, message, innerException) { }
    }

    /// <summary>The input is valid but a business rule forbids the operation. HTTP 422.</summary>
    public class BusinessRuleException : PersonalFinanceException
    {
        public BusinessRuleException(string errorCode, string message, Exception innerException = null)
            : base(errorCode, message, innerException) { }
    }

    /// <summary>The account balance (or credit limit) is not enough. HTTP 422.</summary>
    public class InsufficientFundsException : BusinessRuleException
    {
        public InsufficientFundsException(string message, Exception innerException = null)
            : base(ErrorCodes.InsufficientFunds, message, innerException) { }
    }

    /// <summary>The record is locked or a deadlock occurred; the call can be retried. HTTP 409.</summary>
    public class ConcurrencyException : PersonalFinanceException
    {
        public ConcurrencyException(string message, Exception innerException = null)
            : base(ErrorCodes.ConcurrencyConflict, message, innerException) { }
    }

    /// <summary>Unexpected or infrastructure-level database error. HTTP 500 / 503.</summary>
    public class DataAccessException : PersonalFinanceException
    {
        public DataAccessException(string errorCode, string message, Exception innerException = null)
            : base(errorCode, message, innerException) { }
    }
}
