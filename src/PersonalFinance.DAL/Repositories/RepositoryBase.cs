using System;
using System.Collections.Generic;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using PersonalFinance.DAL.Infrastructure;

namespace PersonalFinance.DAL.Repositories
{
    /// <summary>
    /// Shared plumbing: builds package calls, reads SYS_REFCURSOR results
    /// and translates Oracle errors into application exceptions.
    /// </summary>
    internal abstract class RepositoryBase
    {
        private const string ReturnCursorName = "return_value";
        private readonly IDbSession _session;

        protected RepositoryBase(IDbSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>Command for a parameterized SQL statement (bind variables only, never concatenation).</summary>
        protected OracleCommand Text(string sql)
        {
            var cmd = _session.Connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.CommandType = CommandType.Text;
            cmd.BindByName = true;
            return cmd;
        }

        /// <summary>Command for a PL/SQL procedure, e.g. "pkg_account.create_account".</summary>
        protected OracleCommand Procedure(string name)
        {
            var cmd = _session.Connection.CreateCommand();
            cmd.CommandText = name;
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.BindByName = true;
            return cmd;
        }

        /// <summary>
        /// Command for a PL/SQL function that returns SYS_REFCURSOR.
        /// The return-value parameter must be the first parameter.
        /// </summary>
        protected OracleCommand CursorFunction(string name)
        {
            var cmd = Procedure(name);
            var ret = cmd.Parameters.Add(ReturnCursorName, OracleDbType.RefCursor);
            ret.Direction = ParameterDirection.ReturnValue;
            return cmd;
        }

        /// <summary>Executes a function created with <see cref="CursorFunction"/> and maps every row.</summary>
        protected List<T> QueryList<T>(OracleCommand cmd, Func<OracleDataReader, T> map)
        {
            return ReadCursor(cmd, cmd.Parameters[ReturnCursorName], map);
        }

        /// <summary>Executes and returns the first row, or default(T) if there is none.</summary>
        protected T QuerySingleOrDefault<T>(OracleCommand cmd, Func<OracleDataReader, T> map)
        {
            var list = QueryList(cmd, map);
            return list.Count > 0 ? list[0] : default(T);
        }

        /// <summary>Executes the command and maps the rows of the given REF CURSOR parameter.</summary>
        protected List<T> ReadCursor<T>(OracleCommand cmd, OracleParameter cursorParameter, Func<OracleDataReader, T> map)
        {
            return Execute(() =>
            {
                cmd.ExecuteNonQuery();

                var result = new List<T>();
                using (var refCursor = (OracleRefCursor)cursorParameter.Value)
                using (var reader = refCursor.GetDataReader())
                {
                    while (reader.Read())
                    {
                        result.Add(map(reader));
                    }
                }
                return result;
            });
        }

        protected void ExecuteNonQuery(OracleCommand cmd)
        {
            Execute(() => cmd.ExecuteNonQuery());
        }

        protected static T Execute<T>(Func<T> action)
        {
            try
            {
                return action();
            }
            catch (OracleException ex)
            {
                throw OracleErrorTranslator.Translate(ex);
            }
        }
    }
}
