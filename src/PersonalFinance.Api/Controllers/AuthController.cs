using System;
using System.Web.Http;
using System.Web.Http.Description;
using PersonalFinance.Api.Security;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Controllers
{
    /// <summary>Registration, login and the current user.</summary>
    [RoutePrefix("api/auth")]
    public class AuthController : ApiControllerBase
    {
        private readonly IAuthService _auth;
        private readonly ITokenService _tokens;

        public AuthController(IAuthService auth, ITokenService tokens)
        {
            _auth = auth;
            _tokens = tokens;
        }

        /// <summary>Creates a user and logs them in.</summary>
        /// <remarks>Password: 8-128 characters with at least one letter and one digit.</remarks>
        /// <response code="201">Registered; the body contains an access token.</response>
        /// <response code="400">Invalid e-mail or weak password.</response>
        /// <response code="409">EMAIL_ALREADY_REGISTERED</response>
        [AllowAnonymous]
        [HttpPost, Route("register")]
        [ResponseType(typeof(AuthResponse))]
        public IHttpActionResult Register(RegisterRequest request)
        {
            var user = _auth.Register(request);
            return Created(new Uri(Request.RequestUri, "/api/auth/me"), CreateResponse(user));
        }

        /// <summary>Exchanges e-mail and password for an access token.</summary>
        /// <remarks>Send the token as "Authorization: Bearer &lt;accessToken&gt;" on every other request.</remarks>
        /// <response code="200">Logged in.</response>
        /// <response code="401">INVALID_CREDENTIALS (same answer for an unknown e-mail and a wrong password).</response>
        [AllowAnonymous]
        [HttpPost, Route("login")]
        [ResponseType(typeof(AuthResponse))]
        public IHttpActionResult Login(LoginRequest request)
        {
            var user = _auth.Login(request);
            return Ok(CreateResponse(user));
        }

        /// <summary>The user the access token belongs to.</summary>
        [HttpGet, Route("me")]
        [ResponseType(typeof(UserProfile))]
        public IHttpActionResult Me()
        {
            return Ok(_auth.GetProfile(UserId));
        }

        private AuthResponse CreateResponse(UserProfile user)
        {
            var token = _tokens.Issue(user);
            return new AuthResponse
            {
                AccessToken = token.Token,
                TokenType = "Bearer",
                ExpiresAt = new DateTimeOffset(token.ExpiresAtUtc, TimeSpan.Zero),
                ExpiresIn = (int)Math.Max(0, (token.ExpiresAtUtc - DateTime.UtcNow).TotalSeconds),
                User = user
            };
        }
    }

    /// <summary>Returned by register and login.</summary>
    public sealed class AuthResponse
    {
        /// <summary>JWT to send as "Authorization: Bearer &lt;accessToken&gt;".</summary>
        public string AccessToken { get; set; }

        /// <summary>Always "Bearer".</summary>
        public string TokenType { get; set; }

        /// <summary>Seconds until the token expires.</summary>
        public int ExpiresIn { get; set; }

        /// <summary>Expiry time (UTC, with offset).</summary>
        public DateTimeOffset ExpiresAt { get; set; }

        public UserProfile User { get; set; }
    }
}
