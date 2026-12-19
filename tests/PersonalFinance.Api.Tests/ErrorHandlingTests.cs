using System;
using System.Net.Http;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Tests
{
    [TestFixture]
    public class ErrorHandlingTests : ApiTestBase
    {
        private void GetByIdThrows(Exception exception)
        {
            Accounts.Setup(s => s.GetById(DemoUserId, 5)).Throws(exception);
        }

        [Test]
        public async Task Validation_Returns400WithCodeAndMessage()
        {
            GetByIdThrows(new ValidationException(ErrorCodes.InvalidAmount, "Amount must be greater than zero."));

            var error = await AssertError(await Client.GetAsync("/api/accounts/5"), 400, ErrorCodes.InvalidAmount);
            Assert.That((string)error["message"], Is.EqualTo("Amount must be greater than zero."));
        }

        [Test]
        public async Task NotFound_Returns404()
        {
            GetByIdThrows(new NotFoundException(ErrorCodes.AccountNotFound, "Account 5 was not found."));

            await AssertError(await Client.GetAsync("/api/accounts/5"), 404, ErrorCodes.AccountNotFound);
        }

        [Test]
        public async Task InsufficientFunds_Returns422()
        {
            Transactions.Setup(s => s.Post(DemoUserId, It.IsAny<PostTransactionRequest>()))
                        .Throws(new InsufficientFundsException("Insufficient funds in account 1."));

            var response = await Client.PostAsync("/api/transactions",
                Json("{\"accountId\":1,\"transactionType\":\"Expense\",\"amount\":10,\"transactionDate\":\"2026-06-15\"}"));

            await AssertError(response, 422, ErrorCodes.InsufficientFunds);
        }

        [Test]
        public async Task Conflict_Returns409()
        {
            GetByIdThrows(new ConflictException(ErrorCodes.DuplicateName, "Name already used."));
            await AssertError(await Client.GetAsync("/api/accounts/5"), 409, ErrorCodes.DuplicateName);
        }

        [Test]
        public async Task Concurrency_Returns409()
        {
            GetByIdThrows(new ConcurrencyException("Locked."));
            await AssertError(await Client.GetAsync("/api/accounts/5"), 409, ErrorCodes.ConcurrencyConflict);
        }

        [Test]
        public async Task DatabaseUnavailable_Returns503()
        {
            GetByIdThrows(new DataAccessException(ErrorCodes.DatabaseUnavailable, "The database is unavailable."));
            await AssertError(await Client.GetAsync("/api/accounts/5"), 503, ErrorCodes.DatabaseUnavailable);
        }

        [Test]
        public async Task UnexpectedException_Returns500WithoutLeakingDetails()
        {
            GetByIdThrows(new InvalidOperationException("ORA-00942 secret table name"));

            var response = await Client.GetAsync("/api/accounts/5");
            var body = await response.Content.ReadAsStringAsync();

            await AssertError(response, 500, ErrorCodes.InternalError);
            Assert.That(body, Does.Not.Contain("secret"));
            Assert.That(body, Does.Not.Contain("ORA-"));
        }

        [Test]
        public async Task MalformedJson_Returns400InvalidRequest()
        {
            var response = await Client.PostAsync("/api/transactions", Json("{ this is not json"));

            await AssertError(response, 400, ErrorCodes.InvalidRequest);
            Transactions.Verify(s => s.Post(It.IsAny<long>(), It.IsAny<PostTransactionRequest>()), Times.Never);
        }

        [Test]
        public async Task WrongFieldType_Returns400NamingTheField()
        {
            var response = await Client.PostAsync("/api/transactions",
                Json("{\"accountId\":1,\"transactionType\":\"Expense\",\"amount\":\"abc\",\"transactionDate\":\"2026-06-15\"}"));

            var error = await AssertError(response, 400, ErrorCodes.InvalidRequest);
            Assert.That((string)error["message"], Does.Contain("amount"));
        }

        [Test]
        public async Task UnknownEnumValue_Returns400()
        {
            var response = await Client.PostAsync("/api/transactions",
                Json("{\"accountId\":1,\"transactionType\":\"Lottery\",\"amount\":10,\"transactionDate\":\"2026-06-15\"}"));

            await AssertError(response, 400, ErrorCodes.InvalidRequest);
        }

        [Test]
        public async Task UnknownRoute_Returns404WithStandardBody()
        {
            await AssertError(await Client.GetAsync("/api/does-not-exist"), 404, ErrorCodes.RouteNotFound);
        }

        [Test]
        public async Task WrongHttpMethod_Returns405()
        {
            var response = await Client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/accounts"));

            Assert.That((int)response.StatusCode, Is.EqualTo(405));
        }

        [Test]
        public async Task NullBody_IsPassedToServiceWhichRejectsIt()
        {
            Accounts.Setup(s => s.Create(DemoUserId, null))
                    .Throws(new ValidationException(ErrorCodes.InvalidArgument, "Request body is required."));

            var response = await Client.PostAsync("/api/accounts", Json(""));

            await AssertError(response, 400, ErrorCodes.InvalidArgument);
        }

        [Test]
        public async Task ClientErrorsDoNotBreakSubsequentRequests()
        {
            GetByIdThrows(new NotFoundException(ErrorCodes.AccountNotFound, "nope"));
            Accounts.Setup(s => s.GetById(DemoUserId, 6)).Returns(new Account { AccountId = 6 });

            await Client.GetAsync("/api/accounts/5");
            var ok = await Client.GetAsync("/api/accounts/6");

            Assert.That((int)ok.StatusCode, Is.EqualTo(200));
        }
    }
}
