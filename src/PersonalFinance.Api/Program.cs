using System;
using System.Diagnostics;
using System.Threading;
using Microsoft.Owin.Hosting;
using PersonalFinance.Api.Configuration;

namespace PersonalFinance.Api
{
    /// <summary>Self-hosts the API:  PersonalFinance.Api.exe  (stop with Ctrl+C).</summary>
    public static class Program
    {
        public static int Main()
        {
            Trace.Listeners.Add(new ConsoleTraceListener(useErrorStream: true));
            var settings = ApiSettings.Load();

            if (string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                Console.Error.WriteLine("No database connection string. Set the " + ApiSettings.ConnectionVariable
                    + " environment variable, e.g.:");
                Console.Error.WriteLine("  $env:" + ApiSettings.ConnectionVariable
                    + " = \"User Id=FINANCE_APP;Password=...;Data Source=localhost:1521/FREEPDB1\"");
                return 1;
            }

            var stop = new ManualResetEventSlim();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                stop.Set();
            };

            using (WebApp.Start(settings.BaseUrl, app => Startup.Configure(app, settings)))
            {
                var root = settings.BaseUrl.TrimEnd('/');
                Console.WriteLine("Personal Finance API is running at " + root);
                Console.WriteLine("Swagger UI: " + root + "/swagger/ui/index");
                Console.WriteLine("Press Ctrl+C to stop.");
                stop.Wait();
            }

            return 0;
        }
    }
}
