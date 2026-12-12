using System;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace PersonalFinance.DAL.Infrastructure
{
    /// <summary>Small helpers that keep the repositories short and readable.</summary>
    internal static class OracleCommandExtensions
    {
        public static OracleParameter AddIn(this OracleCommand cmd, string name, OracleDbType type, object value)
        {
            var p = cmd.Parameters.Add(name, type);
            p.Direction = ParameterDirection.Input;
            p.Value = value ?? DBNull.Value;
            return p;
        }

        public static OracleParameter AddIn(this OracleCommand cmd, string name, long value)
            => cmd.AddIn(name, OracleDbType.Int64, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, long? value)
            => cmd.AddIn(name, OracleDbType.Int64, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, int value)
            => cmd.AddIn(name, OracleDbType.Int32, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, decimal value)
            => cmd.AddIn(name, OracleDbType.Decimal, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, decimal? value)
            => cmd.AddIn(name, OracleDbType.Decimal, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, string value)
            => cmd.AddIn(name, OracleDbType.Varchar2, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, DateTime value)
            => cmd.AddIn(name, OracleDbType.Date, value);

        public static OracleParameter AddIn(this OracleCommand cmd, string name, DateTime? value)
            => cmd.AddIn(name, OracleDbType.Date, value);

        public static OracleParameter AddOut(this OracleCommand cmd, string name, OracleDbType type)
        {
            var p = cmd.Parameters.Add(name, type);
            p.Direction = ParameterDirection.Output;
            return p;
        }

        public static long GetLong(this OracleParameter p)
        {
            return ((OracleDecimal)p.Value).ToInt64();
        }

        public static decimal GetDecimal(this OracleParameter p)
        {
            return ToDecimal((OracleDecimal)p.Value);
        }

        /// <summary>
        /// Oracle NUMBER can hold more digits than System.Decimal (38 vs 28-29).
        /// Rounding to 28 significant digits avoids an InvalidCastException on computed values.
        /// </summary>
        internal static decimal ToDecimal(OracleDecimal value)
        {
            return (decimal)OracleDecimal.SetPrecision(value, 28);
        }
    }

    /// <summary>Null-safe, name-based getters for <see cref="OracleDataReader"/>.</summary>
    internal static class OracleDataReaderExtensions
    {
        public static long GetLong(this OracleDataReader r, string column)
        {
            return r.GetOracleDecimal(r.GetOrdinal(column)).ToInt64();
        }

        public static long? GetNullableLong(this OracleDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? (long?)null : r.GetOracleDecimal(i).ToInt64();
        }

        public static int GetInt(this OracleDataReader r, string column)
        {
            return r.GetOracleDecimal(r.GetOrdinal(column)).ToInt32();
        }

        public static int? GetNullableInt(this OracleDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? (int?)null : r.GetOracleDecimal(i).ToInt32();
        }

        public static decimal GetDecimal(this OracleDataReader r, string column)
        {
            return OracleCommandExtensions.ToDecimal(r.GetOracleDecimal(r.GetOrdinal(column)));
        }

        public static decimal? GetNullableDecimal(this OracleDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? (decimal?)null : OracleCommandExtensions.ToDecimal(r.GetOracleDecimal(i));
        }

        public static string GetStringOrNull(this OracleDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : r.GetString(i);
        }

        public static DateTime GetDate(this OracleDataReader r, string column)
        {
            return r.GetDateTime(r.GetOrdinal(column));
        }

        public static DateTime? GetNullableDate(this OracleDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? (DateTime?)null : r.GetDateTime(i);
        }

        /// <summary>Maps CHAR(1) 'Y'/'N' flags to bool.</summary>
        public static bool GetYesNo(this OracleDataReader r, string column)
        {
            return string.Equals(r.GetStringOrNull(column), "Y", StringComparison.OrdinalIgnoreCase);
        }

        public static TEnum GetEnum<TEnum>(this OracleDataReader r, string column) where TEnum : struct
        {
            return DbEnum.FromDb<TEnum>(r.GetStringOrNull(column));
        }
    }
}
