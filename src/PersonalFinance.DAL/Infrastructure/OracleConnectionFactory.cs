using System;
using System.Configuration;
using Oracle.ManagedDataAccess.Client;

namespace PersonalFinance.DAL.Infrastructure
{
    /// <summary>Creates open Oracle connections.</summary>
    public interface IConnectionFactory
    {
        OracleConnection CreateOpenConnection();
    }

    public class OracleConnectionFactory : IConnectionFactory
    {
        /// <summary>Name of the entry in &lt;connectionStrings&gt; (App.config / Web.config).</summary>
        public const string DefaultConnectionStringName = "PersonalFinanceDb";

        private readonly string _connectionString;

        public OracleConnectionFactory(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", nameof(connectionString));
            }

            _connectionString = connectionString;
        }

        /// <summary>Reads the connection string from the configuration file.</summary>
        public static OracleConnectionFactory FromConfig(string name = DefaultConnectionStringName)
        {
            var settings = ConfigurationManager.ConnectionStrings[name];
            if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                throw new ConfigurationErrorsException(
                    "Connection string '" + name + "' was not found in the configuration file.");
            }

            return new OracleConnectionFactory(settings.ConnectionString);
        }

        public OracleConnection CreateOpenConnection()
        {
            var connection = new OracleConnection(_connectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch (OracleException ex)
            {
                connection.Dispose();
                throw OracleErrorTranslator.Translate(ex);
            }
        }
    }
}
