using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Tests
{
    [TestFixture]
    public class EndpointTests : ApiTestBase
    {
        [Test]
        public async Task Health_ReturnsOk()
        {
            var response = await Client.GetAsync("/api/health");

            Assert.That((int)response.StatusCode, Is.EqualTo(200));
            Assert.That((string)(await ReadJson(response))["status"], Is.EqualTo("ok"));
        }

        // ---------- JSON conventions ----------

        [Test]
        public async Task Accounts_UseCamelCaseAndEnumNames()
        {
            Accounts.Setup(s => s.GetAll(DemoUserId, false)).Returns(new[]
            {
                new Account { AccountId = 3, AccountName = "Card", AccountType = AccountType.CreditCard, CreditLimit = 40000m }
            });

            var json = await ReadJson(await Client.GetAsync("/api/accounts"));

            Assert.That((long)json[0]["accountId"], Is.EqualTo(3));
            Assert.That((string)json[0]["accountType"], Is.EqualTo("CreditCard"));
            Assert.That((decimal)json[0]["creditLimit"], Is.EqualTo(40000m));
        }

        // ---------- Current user (temporary, until JWT) ----------

        [Test]
        public async Task NoHeader_UsesDemoUser()
        {
            await Client.GetAsync("/api/accounts");

            Accounts.Verify(s => s.GetAll(DemoUserId, false));
        }

        [Test]
        public async Task UserIdHeader_SelectsUser()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/accounts?includeInactive=true");
            request.Headers.Add("X-User-Id", "5");

            await Client.SendAsync(request);

            Accounts.Verify(s => s.GetAll(5, true));
        }

        [TestCase("abc")]
        [TestCase("-1")]
        public async Task InvalidUserIdHeader_Returns401(string header)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
            request.Headers.Add("X-User-Id", header);

            await AssertError(await Client.SendAsync(request), 401, ErrorCodes.Unauthorized);
        }

        [Test]
        public async Task DemoUserMissing_Returns401()
        {
            Users.Setup(u => u.FindIdByEmail(It.IsAny<string>())).Returns((long?)null);

            await AssertError(await Client.GetAsync("/api/accounts"), 401, ErrorCodes.Unauthorized);
        }

        // ---------- Create = 201 + Location ----------

        [Test]
        public async Task CreateAccount_Returns201WithLocationAndId()
        {
            Accounts.Setup(s => s.Create(DemoUserId, It.Is<CreateAccountRequest>(r =>
                        r.AccountName == "Wallet" && r.AccountType == AccountType.Cash)))
                    .Returns(42);

            var response = await Client.PostAsync("/api/accounts",
                Json("{\"accountName\":\"Wallet\",\"accountType\":\"Cash\",\"openingBalance\":100}"));

            Assert.That((int)response.StatusCode, Is.EqualTo(201));
            Assert.That(response.Headers.Location.AbsolutePath, Is.EqualTo("/api/accounts/42"));
            Assert.That((long)(await ReadJson(response))["id"], Is.EqualTo(42));
        }

        [Test]
        public async Task UpdateAndClose_Return204()
        {
            var update = await Client.PutAsync("/api/accounts/7", Json("{\"accountName\":\"Renamed\"}"));
            var close = await Client.PostAsync("/api/accounts/7/close", null);

            Assert.That((int)update.StatusCode, Is.EqualTo(204));
            Assert.That((int)close.StatusCode, Is.EqualTo(204));
            Accounts.Verify(s => s.Update(DemoUserId, 7, It.Is<UpdateAccountRequest>(r => r.AccountName == "Renamed")));
            Accounts.Verify(s => s.Close(DemoUserId, 7));
        }

        // ---------- Transactions ----------

        [Test]
        public async Task PostExpense_Returns201WithBudgetAlert()
        {
            Transactions.Setup(s => s.Post(DemoUserId, It.IsAny<PostTransactionRequest>()))
                        .Returns(new PostTransactionResult
                        {
                            TransactionId = 100,
                            BudgetAlert = new BudgetAlert { Status = BudgetStatus.Warning, Message = "85% used" }
                        });

            var response = await Client.PostAsync("/api/transactions",
                Json("{\"accountId\":1,\"categoryId\":12,\"transactionType\":\"expense\",\"amount\":250.5,\"transactionDate\":\"2026-06-15\"}"));

            Assert.That((int)response.StatusCode, Is.EqualTo(201));
            Assert.That(response.Headers.Location.AbsolutePath, Is.EqualTo("/api/transactions/100"));

            var json = await ReadJson(response);
            Assert.That((string)json["budgetAlert"]["status"], Is.EqualTo("Warning"));

            Transactions.Verify(s => s.Post(DemoUserId, It.Is<PostTransactionRequest>(r =>
                r.TransactionType == TransactionType.Expense && r.Amount == 250.5m
                && r.TransactionDate == new DateTime(2026, 6, 15) && r.CategoryId == 12)));
        }

        [Test]
        public async Task Search_BindsQueryStringToFilter()
        {
            TransactionFilter captured = null;
            Transactions.Setup(s => s.Search(DemoUserId, It.IsAny<TransactionFilter>()))
                        .Callback<long, TransactionFilter>((_, f) => captured = f)
                        .Returns(new PagedResult<Transaction>(new Transaction[0], 0, 2, 10));

            var response = await Client.GetAsync(
                "/api/transactions?transactionType=Expense&accountId=3&dateFrom=2026-01-01&search=rent&page=2&pageSize=10");

            Assert.That((int)response.StatusCode, Is.EqualTo(200));
            Assert.That(captured.TransactionType, Is.EqualTo(TransactionType.Expense));
            Assert.That(captured.AccountId, Is.EqualTo(3));
            Assert.That(captured.DateFrom, Is.EqualTo(new DateTime(2026, 1, 1)));
            Assert.That(captured.Search, Is.EqualTo("rent"));
            Assert.That(captured.Page, Is.EqualTo(2));
            Assert.That(captured.PageSize, Is.EqualTo(10));

            var json = await ReadJson(response);
            Assert.That((int)json["totalPages"], Is.EqualTo(0));
        }

        [Test]
        public async Task Transfer_Returns201WithReference()
        {
            Transactions.Setup(s => s.Transfer(DemoUserId, It.IsAny<TransferRequest>())).Returns(1005);

            var response = await Client.PostAsync("/api/transactions/transfers",
                Json("{\"fromAccountId\":1,\"toAccountId\":2,\"amount\":500,\"transactionDate\":\"2026-06-15\"}"));

            Assert.That((int)response.StatusCode, Is.EqualTo(201));
            Assert.That((long)(await ReadJson(response))["transferRef"], Is.EqualTo(1005));
        }

        [Test]
        public async Task Reverse_Returns204()
        {
            var response = await Client.PostAsync("/api/transactions/9/reverse", null);

            Assert.That((int)response.StatusCode, Is.EqualTo(204));
            Transactions.Verify(s => s.Reverse(DemoUserId, 9));
        }

        // ---------- Defaults from the clock ----------

        [Test]
        public async Task Budgets_DefaultToCurrentMonth()
        {
            await Client.GetAsync("/api/budgets");

            Budgets.Verify(s => s.GetStatus(DemoUserId, Today));
        }

        [Test]
        public async Task CategoryBreakdown_DefaultsToCurrentMonthToDate()
        {
            await Client.GetAsync("/api/reports/category-breakdown?type=Income&currency=usd");

            Reports.Verify(s => s.GetCategoryBreakdown(DemoUserId, new DateTime(2026, 6, 1), Today, CategoryType.Income, "usd"));
        }

        [Test]
        public async Task Statement_UsesGivenRange()
        {
            await Client.GetAsync("/api/reports/accounts/4/statement?from=2026-03-01&to=2026-03-31");

            Reports.Verify(s => s.GetAccountStatement(DemoUserId, 4, new DateTime(2026, 3, 1), new DateTime(2026, 3, 31)));
        }

        [Test]
        public async Task SavingsGoalContribution_Returns204()
        {
            var response = await Client.PostAsync("/api/savings-goals/3/contributions", Json("{\"amount\":2500}"));

            Assert.That((int)response.StatusCode, Is.EqualTo(204));
            Goals.Verify(s => s.AddContribution(DemoUserId, 3, 2500m));
        }

        // ---------- Calculators ----------

        [Test]
        public async Task TimeDepositCalculator_DoesNotNeedAUser()
        {
            Calculator.Setup(c => c.CalculateTimeDeposit(It.IsAny<TimeDepositRequest>()))
                      .Returns(new TimeDepositResult { TotalNetInterest = 3353.43m });

            var response = await Client.PostAsync("/api/calculators/time-deposit",
                Json("{\"principal\":100000,\"annualInterestRate\":45,\"termDays\":32,\"withholdingTaxRate\":15}"));

            Assert.That((int)response.StatusCode, Is.EqualTo(200));
            Assert.That((decimal)(await ReadJson(response))["totalNetInterest"], Is.EqualTo(3353.43m));
            Users.Verify(u => u.FindIdByEmail(It.IsAny<string>()), Times.Never);
        }

        // ---------- CORS ----------

        [Test]
        public async Task Cors_PreflightFromAllowedOrigin_IsAccepted()
        {
            var request = new HttpRequestMessage(HttpMethod.Options, "/api/accounts");
            request.Headers.Add("Origin", AllowedOrigin);
            request.Headers.Add("Access-Control-Request-Method", "POST");
            request.Headers.Add("Access-Control-Request-Headers", "content-type");

            var response = await Client.SendAsync(request);

            Assert.That((int)response.StatusCode, Is.EqualTo(200));
            Assert.That(response.Headers.GetValues("Access-Control-Allow-Origin").Single(), Is.EqualTo(AllowedOrigin));
        }

        [Test]
        public async Task Cors_OtherOrigin_GetsNoAllowHeader()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
            request.Headers.Add("Origin", "https://evil.example.com");

            var response = await Client.SendAsync(request);

            Assert.That(response.Headers.Contains("Access-Control-Allow-Origin"), Is.False);
        }

        // ---------- Swagger ----------

        [Test]
        public async Task Swagger_DocumentListsEndpointsAndUserHeader()
        {
            var response = await Client.GetAsync("/swagger/docs/v1");
            var doc = await response.Content.ReadAsStringAsync();

            Assert.That((int)response.StatusCode, Is.EqualTo(200));
            Assert.That(doc, Does.Contain("/api/accounts"));
            Assert.That(doc, Does.Contain("/api/calculators/time-deposit"));
            Assert.That(doc, Does.Contain("X-User-Id"));
        }

        [Test]
        public async Task SwaggerUi_IsServed()
        {
            var response = await Client.GetAsync("/swagger/ui/index");

            Assert.That((int)response.StatusCode, Is.EqualTo(200));
        }
    }
}
