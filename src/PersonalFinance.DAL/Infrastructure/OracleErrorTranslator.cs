using System;
using System.Text.RegularExpressions;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.DAL.Infrastructure
{
    /// <summary>
    /// Converts <see cref="OracleException"/> into typed application exceptions.
    /// Application errors (-20001 … -20017) come from PKG_ERRORS in the database.
    /// </summary>
    public static class OracleErrorTranslator
    {
        private static readonly Regex OraPrefix = new Regex(@"^ORA-\d{5}:\s*", RegexOptions.Compiled);

        public static PersonalFinanceException Translate(OracleException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));

            var message = ExtractMessage(ex);

            // ODP.NET reports ORA-20003 as Number = 20003 (positive)
            switch (ex.Number)
            {
                // ---- Application errors raised by PKG_ERRORS ----
                case 20001: return new NotFoundException(ErrorCodes.AccountNotFound, message, ex);
                case 20002: return new BusinessRuleException(ErrorCodes.AccountInactive, message, ex);
                case 20003: return new InsufficientFundsException(message, ex);
                case 20004: return new ValidationException(ErrorCodes.InvalidAmount, message, ex);
                case 20005: return new BusinessRuleException(ErrorCodes.CurrencyMismatch, message, ex);
                case 20006: return new ValidationException(ErrorCodes.SameAccountTransfer, message, ex);
                case 20007: return new ValidationException(ErrorCodes.InvalidCategory, message, ex);
                case 20008: return new ConflictException(ErrorCodes.DuplicateName, message, ex);
                case 20009: return new NotFoundException(ErrorCodes.TransactionNotFound, message, ex);
                case 20010: return new BusinessRuleException(ErrorCodes.AlreadyReversed, message, ex);
                case 20011: return new BusinessRuleException(ErrorCodes.BalanceNotZero, message, ex);
                case 20012: return new ValidationException(ErrorCodes.InvalidArgument, message, ex);
                case 20013: return new NotFoundException(ErrorCodes.BudgetNotFound, message, ex);
                case 20014: return new NotFoundException(ErrorCodes.GoalNotFound, message, ex);
                case 20015: return new BusinessRuleException(ErrorCodes.GoalNotActive, message, ex);
                case 20016: return new ConflictException(ErrorCodes.EmailAlreadyRegistered, message, ex);
                case 20017: return new NotFoundException(ErrorCodes.UserNotFound, message, ex);

                // ---- Constraint violations (last line of defense) ----
                case 1:     // ORA-00001 unique constraint violated
                    return new ConflictException(ErrorCodes.DuplicateValue,
                        "A record with the same unique value already exists.", ex);
                case 2290:  // ORA-02290 check constraint violated
                    return new ValidationException(ErrorCodes.ConstraintViolation,
                        "The data violates a database rule.", ex);
                case 2291:  // ORA-02291 parent key not found
                    return new ValidationException(ErrorCodes.ReferenceNotFound,
                        "A referenced record does not exist.", ex);
                case 2292:  // ORA-02292 child record found
                    return new ConflictException(ErrorCodes.ReferenceInUse,
                        "The record is in use and cannot be removed.", ex);

                // ---- Locking ----
                case 54:    // ORA-00054 resource busy (NOWAIT)
                case 60:    // ORA-00060 deadlock detected
                case 30006: // ORA-30006 resource busy (WAIT timeout)
                    return new ConcurrencyException(
                        "The record is being updated by another request. Please try again.", ex);

                // ---- Connectivity / authentication ----
                case 1017:  // invalid username/password
                case 12154: // could not resolve connect identifier
                case 12170: // connect timeout
                case 12514: // listener does not know of service
                case 12541: // no listener
                case 12543: // destination host unreachable
                case 3113:  // end-of-file on communication channel
                case 3135:  // connection lost contact
                case 50201: // ODP.NET 23+: wraps network errors such as ORA-12541
                    return new DataAccessException(ErrorCodes.DatabaseUnavailable,
                        "The database is unavailable or the credentials are invalid.", ex);

                default:
                    return new DataAccessException(ErrorCodes.DatabaseError,
                        "An unexpected database error occurred.", ex);
            }
        }

        /// <summary>
        /// "ORA-20003: Insufficient funds ...\nORA-06512: at ..." -> "Insufficient funds ..."
        /// </summary>
        internal static string ExtractMessage(OracleException ex)
        {
            var text = ex.Message ?? string.Empty;
            var firstLine = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var line = firstLine.Length > 0 ? firstLine[0] : text;
            return OraPrefix.Replace(line, string.Empty).Trim();
        }
    }
}
