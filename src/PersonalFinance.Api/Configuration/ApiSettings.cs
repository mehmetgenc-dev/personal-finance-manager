using System;
using System.Configuration;
using System.Globalization;
using System.Linq;

namespace PersonalFinance.Api.Configuration
{
    /// <summary>
    /// Runtime settings. Environment variables win over App.config so that secrets
    /// (the connection string and the JWT signing key) never have to be committed.
    /// </summary>
    public sealed class ApiSettings
    {
        public const string ConnectionVariable = "PFM_DB_CONNECTION";
        public const string BaseUrlVariable = "PFM_API_URL";
        public const string JwtSecretVariable = "PFM_JWT_SECRET";

        /// <summary>HS256 needs a key of at least 256 bits.</summary>
        public const int MinJwtSecretLength = 32;

        public string BaseUrl { get; set; } = "http://localhost:5000";
        public string ConnectionString { get; set; }
        public string[] CorsOrigins { get; set; } = { "http://localhost:5173" };

        /// <summary>HMAC-SHA256 signing key for access tokens (from PFM_JWT_SECRET).</summary>
        public string JwtSecret { get; set; }
        public string JwtIssuer { get; set; } = "personal-finance-manager";
        public string JwtAudience { get; set; } = "personal-finance-manager-client";
        public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromMinutes(60);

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

            settings.JwtSecret = Environment.GetEnvironmentVariable(JwtSecretVariable);
            settings.JwtIssuer = FirstNonEmpty(app["Jwt.Issuer"], settings.JwtIssuer);
            settings.JwtAudience = FirstNonEmpty(app["Jwt.Audience"], settings.JwtAudience);

            int minutes;
            if (int.TryParse(app["Jwt.TokenLifetimeMinutes"], NumberStyles.None, CultureInfo.InvariantCulture, out minutes)
                && minutes > 0)
            {
                settings.TokenLifetime = TimeSpan.FromMinutes(minutes);
            }

            return settings;
        }

        /// <returns>A message describing the problem, or null if the settings can be used.</returns>
        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                return "No database connection string. Set the " + ConnectionVariable + " environment variable, e.g.:"
                       + Environment.NewLine + "  $env:" + ConnectionVariable
                       + " = \"User Id=FINANCE_APP;Password=...;Data Source=localhost:1521/FREEPDB1\"";
            }

            if (string.IsNullOrEmpty(JwtSecret) || JwtSecret.Length < MinJwtSecretLength)
            {
                return "No JWT signing key. Set the " + JwtSecretVariable + " environment variable to a random value of at least "
                       + MinJwtSecretLength + " characters, e.g.:" + Environment.NewLine
                       + "  $env:" + JwtSecretVariable + " = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))";
            }

            return null;
        }

        private static string FirstNonEmpty(params string[] values)
        {
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        }
    }
}
