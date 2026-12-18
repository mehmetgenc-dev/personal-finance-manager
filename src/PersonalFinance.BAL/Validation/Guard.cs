using System;
using System.Collections.Generic;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.BAL.Validation
{
    /// <summary>
    /// Input checks done before any database call. The database repeats the critical
    /// ones, but failing here is faster and gives clearer messages.
    /// Every method throws <see cref="ValidationException"/> (HTTP 400).
    /// </summary>
    internal static class Guard
    {
        public static readonly IReadOnlyCollection<string> SupportedCurrencies =
            new[] { "TRY", "USD", "EUR", "GBP" };

        public static void Id(long value, string field)
        {
            if (value <= 0)
            {
                throw Invalid(ErrorCodes.InvalidArgument, field + " must be a positive id.");
            }
        }

        public static void OptionalId(long? value, string field)
        {
            if (value.HasValue) Id(value.Value, field);
        }

        /// <summary>Trims the value and checks that it is present and not too long.</summary>
        public static string RequiredText(string value, string field, int maxLength)
        {
            var trimmed = value?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                throw Invalid(ErrorCodes.InvalidArgument, field + " is required.");
            }

            if (trimmed.Length > maxLength)
            {
                throw Invalid(ErrorCodes.InvalidArgument,
                    field + " cannot be longer than " + maxLength + " characters.");
            }

            return trimmed;
        }

        /// <summary>Trims the value; empty becomes null.</summary>
        public static string OptionalText(string value, string field, int maxLength)
        {
            var trimmed = value?.Trim();
            if (string.IsNullOrEmpty(trimmed)) return null;

            if (trimmed.Length > maxLength)
            {
                throw Invalid(ErrorCodes.InvalidArgument,
                    field + " cannot be longer than " + maxLength + " characters.");
            }

            return trimmed;
        }

        /// <summary>Money amount: greater than zero with at most two decimals.</summary>
        public static void PositiveAmount(decimal value, string field)
        {
            if (value <= 0)
            {
                throw Invalid(ErrorCodes.InvalidAmount, field + " must be greater than zero.");
            }

            MaxTwoDecimals(value, field);
        }

        /// <summary>Money amount: zero or more with at most two decimals.</summary>
        public static void NonNegativeAmount(decimal value, string field)
        {
            if (value < 0)
            {
                throw Invalid(ErrorCodes.InvalidAmount, field + " cannot be negative.");
            }

            MaxTwoDecimals(value, field);
        }

        public static void MaxTwoDecimals(decimal value, string field)
        {
            if (decimal.Round(value, 2) != value)
            {
                throw Invalid(ErrorCodes.InvalidAmount, field + " can have at most 2 decimal places.");
            }
        }

        public static void Range(decimal value, decimal min, decimal max, string field)
        {
            if (value < min || value > max)
            {
                throw Invalid(ErrorCodes.InvalidArgument,
                    field + " must be between " + min + " and " + max + ".");
            }
        }

        public static void Range(int value, int min, int max, string field)
        {
            if (value < min || value > max)
            {
                throw Invalid(ErrorCodes.InvalidArgument,
                    field + " must be between " + min + " and " + max + ".");
            }
        }

        /// <summary>Upper-cases the code and checks that it is supported. Null/empty defaults to TRY.</summary>
        public static string Currency(string value)
        {
            var code = string.IsNullOrWhiteSpace(value) ? "TRY" : value.Trim().ToUpperInvariant();
            if (!((ICollection<string>)SupportedCurrencies).Contains(code))
            {
                throw Invalid(ErrorCodes.InvalidArgument,
                    "Currency must be one of: " + string.Join(", ", SupportedCurrencies) + ".");
            }

            return code;
        }

        public static void DefinedEnum<TEnum>(TEnum value, string field) where TEnum : struct
        {
            if (!Enum.IsDefined(typeof(TEnum), value))
            {
                throw Invalid(ErrorCodes.InvalidArgument, field + " has an unknown value: " + value + ".");
            }
        }

        public static void NotInFuture(DateTime value, DateTime today, string field)
        {
            if (value.Date > today.Date)
            {
                throw Invalid(ErrorCodes.InvalidArgument, field + " cannot be in the future.");
            }
        }

        public static void DateRange(DateTime? from, DateTime? to)
        {
            if (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)
            {
                throw Invalid(ErrorCodes.InvalidArgument, "Start date must be on or before the end date.");
            }
        }

        public static ValidationException Invalid(string errorCode, string message)
        {
            return new ValidationException(errorCode, message);
        }
    }
}
