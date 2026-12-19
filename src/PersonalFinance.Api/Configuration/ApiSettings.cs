using System;
using System.Configuration;
using System.Linq;

namespace PersonalFinance.Api.Configuration
{
    /// <summary>
    /// Runtime settings. Environment variables win over App.config so that secrets
    /// (the connection string) never have to be committed.
    /// </summary>
    public sealed class ApiSettings
    {
        public const string ConnectionVariable = "PFM_DB_CONNECTION";
        public const string BaseUrlVariable = "PFM_API_URL";

        public string BaseUrl { get; set; } = "http://localhost:5000";
        public string ConnectionString { get; set; }
        public string[] CorsOrigins { get; set; } = { "http://localhost:5173" };

        /// <summary>Temporary until JWT: requests without a user header act as this user.</summary>
        public string DemoUserEmail { get; set; } = "demo@example.com";

        /// <summary>Temporary until JWT: allows choosing the user with the X-User-Id header.</summary>
        public bool AllowUserIdHeader { get; set; } = true;

        public static ApiSettings Load()
        {
            var app = ConfigurationManager.AppSettings;
            var settings = new ApiSettings();

            settings.BaseUrl = FirstNonEmpty(
                Environment.GetEnvironmentVariable(BaseUrlVariable), app["Api.BaseUrl"], settings.BaseUrl);

            settings.ConnectionString = FirstNonEmpty(
                Environment.GetEnvironmentVariable(ConnectionVariable),
                ConfigurationManager.ConnectionStrings["PersonalFinanceDb"]?.ConnectionString);

            var origins = app["Cors.AllowedOrigins"];
            if (!string.IsNullOrWhiteSpace(origins))
            {
                settings.CorsOrigins = origins.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                              .Select(o => o.Trim().TrimEnd('/'))
                                              .ToArray();
            }

            settings.DemoUserEmail = FirstNonEmpty(app["Auth.DemoUserEmail"], settings.DemoUserEmail);

            bool allowHeader;
            if (bool.TryParse(app["Auth.AllowUserIdHeader"], out allowHeader))
            {
                settings.AllowUserIdHeader = allowHeader;
            }

            return settings;
        }

        private static string FirstNonEmpty(params string[] values)
        {
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        }
    }
}
