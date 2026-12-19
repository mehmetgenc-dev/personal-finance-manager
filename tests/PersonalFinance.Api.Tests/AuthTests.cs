using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using PersonalFinance.Api.Configuration;
using PersonalFinance.Api.Security;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Tests
{
    [TestFixture]
    public class AuthTests : ApiTestBase
    {
        private static readonly UserProfile Ayse = new UserProfile
        {
            UserId = 7,
            Email = "ayse@example.com",
            FullName = "Ayse Yilmaz",
            CreatedAt = new DateTime(2026, 1, 2)
        };

        // ---------- Login / register ----------

        [Test]
        public async Task Login_ReturnsBearerTokenThatOpensProtectedEndpoints()
        {
            Auth.Setup(a => a.Login(It.Is<LoginRequest>(r => r.Email == "ayse@example.com" && r.Password == "Secret123")))
                .Returns(Ayse);
            Auth.Setup(a => a.GetProfile(7)).Returns(Ayse);

            JToken body;
            string text;
            using (var anonymous = CreateAnonymousClient())
            {
                var response = await anonymous.PostAsync("/api/auth/login",
                    Json("{\"email\":\"ayse@example.com\",\"password\":\"Secret123\"}"));
                Assert.That((int)response.StatusCode, Is.EqualTo(200));
                text = await response.Content.ReadAsStringAsync();
                body = JToken.Parse(text);
            }

            Assert.That((string)body["tokenType"], Is.EqualTo("Bearer"));
            Assert.That((int)body["expiresIn"], Is.InRange(3500, 3600));
            Assert.That(text, Does.Match("\"expiresAt\":\"[^\"]+\\+00:00\""), "expiry must carry its UTC offset");
            Assert.That((string)body["user"]["email"], Is.EqualTo("ayse@example.com"));

            var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", (string)body["accessToken"]);
            var me = await CreateAnonymousClient().SendAsync(request);

            Assert.That((int)me.StatusCode, Is.EqualTo(200));
            Assert.That((long)(await ReadJson(me))["userId"], Is.EqualTo(7));
        }

        [Test]
        public void Token_ContainsUserClaimsIssuerAudienceAndExpiry()
        {
            var payload = DecodePayload(TokenFor(42));

            Assert.That((string)payload["sub"], Is.EqualTo("42"));
            Assert.That((string)payload["email"], Is.EqualTo("user42@example.com"));
            Assert.That((string)payload["iss"], Is.EqualTo(Settings.JwtIssuer));
            Assert.That((string)payload["aud"], Is.EqualTo(Settings.JwtAudience));
            Assert.That((long)payload["exp"] - (long)payload["iat"], Is.EqualTo(3600));
            Assert.That(payload["jti"], Is.Not.Null);
        }

        [Test]
        public async Task Login_InvalidCredentials_Returns401()
        {
            Auth.Setup(a => a.Login(It.IsAny<LoginRequest>()))
                .Throws(new UnauthorizedException(ErrorCodes.InvalidCredentials, "E-mail or password is incorrect."));

            using (var anonymous = CreateAnonymousClient())
            {
                var response = await anonymous.PostAsync("/api/auth/login", Json("{\"email\":\"x@example.com\",\"password\":\"nope\"}"));
                await AssertError(response, 401, ErrorCodes.InvalidCredentials);
            }
        }

        [Test]
        public async Task Register_Returns201WithTokenAndLocation()
        {
            Auth.Setup(a => a.Register(It.Is<RegisterRequest>(r => r.FullName == "Ayse Yilmaz"))).Returns(Ayse);

            using (var anonymous = CreateAnonymousClient())
            {
                var response = await anonymous.PostAsync("/api/auth/register",
                    Json("{\"email\":\"ayse@example.com\",\"fullName\":\"Ayse Yilmaz\",\"password\":\"Secret123\"}"));

                Assert.That((int)response.StatusCode, Is.EqualTo(201));
                Assert.That(response.Headers.Location.AbsolutePath, Is.EqualTo("/api/auth/me"));
                Assert.That((string)(await ReadJson(response))["accessToken"], Is.Not.Empty);
            }
        }

        [Test]
        public async Task Register_DuplicateEmail_Returns409()
        {
            Auth.Setup(a => a.Register(It.IsAny<RegisterRequest>()))
                .Throws(new ConflictException(ErrorCodes.EmailAlreadyRegistered, "Already registered."));

            using (var anonymous = CreateAnonymousClient())
            {
                var response = await anonymous.PostAsync("/api/auth/register",
                    Json("{\"email\":\"a@example.com\",\"fullName\":\"A\",\"password\":\"Secret123\"}"));
                await AssertError(response, 409, ErrorCodes.EmailAlreadyRegistered);
            }
        }

        // ---------- Protected endpoints ----------

        [Test]
        public async Task NoToken_Returns401WithChallenge_AndServiceIsNotCalled()
        {
            using (var anonymous = CreateAnonymousClient())
            {
                var response = await anonymous.GetAsync("/api/accounts");

                await AssertError(response, 401, ErrorCodes.Unauthorized);
                Assert.That(response.Headers.WwwAuthenticate.Single().Scheme, Is.EqualTo("Bearer"));
            }

            Accounts.Verify(s => s.GetAll(It.IsAny<long>(), It.IsAny<bool>()), Times.Never);
        }

        [Test]
        public async Task ExpiredToken_Returns401TokenExpired()
        {
            var issuedTwoHoursAgo = new JwtTokenService(Settings, () => DateTime.UtcNow.AddHours(-2));
            var token = issuedTwoHoursAgo.Issue(Ayse).Token;

            var response = await SendWithToken("/api/accounts", token);

            var error = await AssertError(response, 401, ErrorCodes.TokenExpired);
            Assert.That((string)error["message"], Does.Contain("expired"));
            Assert.That(response.Headers.WwwAuthenticate.Single().Parameter, Is.EqualTo("error=\"invalid_token\""));
        }

        [Test]
        public async Task TokenSignedWithAnotherKey_Returns401InvalidToken()
        {
            var forger = new JwtTokenService(new ApiSettings { JwtSecret = "another-key-another-key-another-key-123" });

            await AssertError(await SendWithToken("/api/accounts", forger.Issue(Ayse).Token), 401, ErrorCodes.InvalidToken);
        }

        [Test]
        public async Task TokenForAnotherAudience_Returns401InvalidToken()
        {
            var otherApp = new JwtTokenService(new ApiSettings { JwtSecret = JwtSecret, JwtAudience = "some-other-app" });

            await AssertError(await SendWithToken("/api/accounts", otherApp.Issue(Ayse).Token), 401, ErrorCodes.InvalidToken);
        }

        [Test]
        public async Task UnsignedAlgNoneToken_Returns401InvalidToken()
        {
            var valid = TokenFor(DemoUserId).Split('.');
            var header = Base64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
            var unsigned = header + "." + valid[1] + ".";

            await AssertError(await SendWithToken("/api/accounts", unsigned), 401, ErrorCodes.InvalidToken);
        }

        [TestCase("not-a-jwt")]
        [TestCase("a.b.c")]
        public async Task GarbageToken_Returns401InvalidToken(string token)
        {
            await AssertError(await SendWithToken("/api/accounts", token), 401, ErrorCodes.InvalidToken);
        }

        [Test]
        public async Task OtherScheme_IsTreatedAsMissingToken()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", "dXNlcjpwYXNz");

            await AssertError(await CreateAnonymousClient().SendAsync(request), 401, ErrorCodes.Unauthorized);
        }

        // ---------- Anonymous endpoints ----------

        [TestCase("/api/health")]
        [TestCase("/swagger/docs/v1")]
        public async Task AnonymousGetEndpoints_WorkWithoutToken(string url)
        {
            using (var anonymous = CreateAnonymousClient())
            {
                Assert.That((int)(await anonymous.GetAsync(url)).StatusCode, Is.EqualTo(200));
            }
        }

        [Test]
        public async Task Calculator_WorksWithoutToken()
        {
            Calculator.Setup(c => c.CalculateTimeDeposit(It.IsAny<TimeDepositRequest>())).Returns(new TimeDepositResult());

            using (var anonymous = CreateAnonymousClient())
            {
                var response = await anonymous.PostAsync("/api/calculators/time-deposit", Json("{\"principal\":1000}"));
                Assert.That((int)response.StatusCode, Is.EqualTo(200));
            }
        }

        [Test]
        public async Task AnonymousEndpoint_IgnoresBadToken()
        {
            Assert.That((int)(await SendWithToken("/api/health", "not-a-jwt")).StatusCode, Is.EqualTo(200));
        }

        // ---------- Settings ----------

        [Test]
        public void Settings_RequireLongEnoughJwtSecret()
        {
            var settings = new ApiSettings { ConnectionString = "Data Source=x", JwtSecret = "short" };

            Assert.That(settings.Validate(), Does.Contain(ApiSettings.JwtSecretVariable));
            Assert.Throws<InvalidOperationException>(() => new JwtTokenService(settings));

            settings.JwtSecret = new string('k', ApiSettings.MinJwtSecretLength);
            Assert.That(settings.Validate(), Is.Null);
        }

        // ---------- helpers ----------

        private Task<HttpResponseMessage> SendWithToken(string url, string token)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
            return CreateAnonymousClient().SendAsync(request);
        }

        private static JObject DecodePayload(string token)
        {
            var part = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
            part = part.PadRight(part.Length + (4 - part.Length % 4) % 4, '=');
            return JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(part)));
        }

        private static string Base64Url(string json)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
