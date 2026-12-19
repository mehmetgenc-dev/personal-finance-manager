using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Autofac;
using Microsoft.Owin.Testing;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using PersonalFinance.Api.Configuration;
using PersonalFinance.Api.Security;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Models;

namespace PersonalFinance.Api.Tests
{
    /// <summary>
    /// Starts the real Web API pipeline in memory for every test.
    /// All services are Moq mocks, so no database is involved.
    /// <see cref="Client"/> sends a valid access token for <see cref="DemoUserId"/>;
    /// <see cref="CreateAnonymousClient"/> sends none.
    /// </summary>
    public abstract class ApiTestBase
    {
        public const long DemoUserId = 22;
        public const string JwtSecret = "unit-test-signing-key-0123456789-abcdefghij";
        public const string AllowedOrigin = "http://localhost:5173";
        public static readonly DateTime Today = new DateTime(2026, 6, 15);

        protected TestServer Server { get; private set; }
        protected HttpClient Client { get; private set; }

        protected Mock<IAccountService> Accounts { get; private set; }
        protected Mock<ICategoryService> Categories { get; private set; }
        protected Mock<ITransactionService> Transactions { get; private set; }
        protected Mock<IBudgetService> Budgets { get; private set; }
        protected Mock<ISavingsGoalService> Goals { get; private set; }
        protected Mock<IReportService> Reports { get; private set; }
        protected Mock<IAuthService> Auth { get; private set; }
        protected Mock<IDepositCalculator> Calculator { get; private set; }

        protected ApiSettings Settings { get; private set; }
        protected JwtTokenService Tokens { get; private set; }

        [SetUp]
        public void StartServer()
        {
            Accounts = new Mock<IAccountService>();
            Categories = new Mock<ICategoryService>();
            Transactions = new Mock<ITransactionService>();
            Budgets = new Mock<IBudgetService>();
            Goals = new Mock<ISavingsGoalService>();
            Reports = new Mock<IReportService>();
            Auth = new Mock<IAuthService>();
            Calculator = new Mock<IDepositCalculator>();

            Settings = new ApiSettings
            {
                ConnectionString = null,
                CorsOrigins = new[] { AllowedOrigin },
                JwtSecret = JwtSecret
            };
            Tokens = new JwtTokenService(Settings);

            Server = TestServer.Create(app => Startup.Configure(app, Settings, builder =>
            {
                builder.RegisterInstance(Accounts.Object).As<IAccountService>();
                builder.RegisterInstance(Categories.Object).As<ICategoryService>();
                builder.RegisterInstance(Transactions.Object).As<ITransactionService>();
                builder.RegisterInstance(Budgets.Object).As<IBudgetService>();
                builder.RegisterInstance(Goals.Object).As<ISavingsGoalService>();
                builder.RegisterInstance(Reports.Object).As<IReportService>();
                builder.RegisterInstance(Auth.Object).As<IAuthService>();
                builder.RegisterInstance(Calculator.Object).As<IDepositCalculator>();
                builder.RegisterInstance(new FixedClock(Today)).As<IClock>();
            }));
            Client = Server.HttpClient;
            Client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", TokenFor(DemoUserId));
        }

        protected string TokenFor(long userId)
        {
            return Tokens.Issue(new UserProfile { UserId = userId, Email = "user" + userId + "@example.com", FullName = "Test User" }).Token;
        }

        /// <summary>A client without an Authorization header (dispose it).</summary>
        protected HttpClient CreateAnonymousClient()
        {
            return Server.HttpClient;
        }

        [TearDown]
        public void StopServer()
        {
            Client?.Dispose();
            Server?.Dispose();
        }

        protected static StringContent Json(string json)
        {
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        protected static async Task<JToken> ReadJson(HttpResponseMessage response)
        {
            var text = await response.Content.ReadAsStringAsync();
            return JToken.Parse(text);
        }

        /// <summary>Asserts the standard error body and returns its "error" object.</summary>
        protected static async Task<JObject> AssertError(HttpResponseMessage response, int status, string code)
        {
            Assert.That((int)response.StatusCode, Is.EqualTo(status));
            Assert.That(response.Content.Headers.ContentType.MediaType, Is.EqualTo("application/json"));

            var error = (JObject)(await ReadJson(response))["error"];
            Assert.That(error, Is.Not.Null, "Body must have an 'error' object");
            Assert.That((string)error["code"], Is.EqualTo(code));
            Assert.That((string)error["message"], Is.Not.Empty);
            Assert.That((string)error["traceId"], Is.Not.Empty);
            return error;
        }
    }

    internal sealed class FixedClock : IClock
    {
        public FixedClock(DateTime today)
        {
            Today = today;
        }

        public DateTime Today { get; }
    }
}
