using System;
using System.Text.RegularExpressions;

namespace PersonalFinance.DAL.Infrastructure
{
    /// <summary>
    /// Converts between C# enums (PascalCase) and database codes (UPPER_SNAKE_CASE).
    /// CreditCard &lt;-&gt; CREDIT_CARD, TransferIn &lt;-&gt; TRANSFER_IN, Ok &lt;-&gt; OK.
    /// </summary>
    internal static class DbEnum
    {
        private static readonly Regex WordBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);

        public static string ToDb<TEnum>(TEnum value) where TEnum : struct
        {
            return WordBoundary.Replace(value.ToString(), "_").ToUpperInvariant();
        }

        public static string ToDb<TEnum>(TEnum? value) where TEnum : struct
        {
            return value.HasValue ? ToDb(value.Value) : null;
        }

        public static TEnum FromDb<TEnum>(string dbValue) where TEnum : struct
        {
            if (string.IsNullOrEmpty(dbValue))
            {
                throw new InvalidOperationException("Cannot map an empty value to " + typeof(TEnum).Name + ".");
            }

            TEnum result;
            if (Enum.TryParse(dbValue.Replace("_", string.Empty), true, out result)
                && Enum.IsDefined(typeof(TEnum), result))
            {
                return result;
            }

            throw new InvalidOperationException(
                "Unknown " + typeof(TEnum).Name + " value from database: '" + dbValue + "'.");
        }
    }
}
