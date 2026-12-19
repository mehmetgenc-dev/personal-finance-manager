using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Controllers;
using PersonalFinance.Api.Errors;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.Api.Security
{
    /// <summary>
    /// Reads "Authorization: Bearer &lt;token&gt;" and, if the token is valid, sets the request's user.
    /// It never rejects a request itself: <see cref="ApiAuthorizeAttribute"/> decides, so
    /// anonymous endpoints (login, health, calculators) keep working with a bad or missing token.
    /// </summary>
    public sealed class JwtAuthenticationHandler : DelegatingHandler
    {
        internal const string AuthErrorKey = "pfm.authError";

        private readonly ITokenService _tokens;

        public JwtAuthenticationHandler(ITokenService tokens)
        {
            _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var header = request.Headers.Authorization;
            if (header != null && string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))
            {
                var check = await _tokens.ValidateAsync(header.Parameter).ConfigureAwait(false);
                if (check.IsValid)
                {
                    request.GetRequestContext().Principal = check.Principal;
                }
                else
                {
                    request.Properties[AuthErrorKey] = check.ErrorCode;
                }
            }

            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// [Authorize] that answers with the standard error body instead of Web API's default
    /// { "message": "Authorization has been denied for this request." }.
    /// Registered globally; endpoints opt out with [AllowAnonymous].
    /// </summary>
    public sealed class ApiAuthorizeAttribute : AuthorizeAttribute
    {
        protected override void HandleUnauthorizedRequest(HttpActionContext actionContext)
        {
            var request = actionContext.Request;

            object stored;
            var code = request.Properties.TryGetValue(JwtAuthenticationHandler.AuthErrorKey, out stored)
                ? (string)stored
                : ErrorCodes.Unauthorized;

            string message;
            switch (code)
            {
                case ErrorCodes.TokenExpired:
                    message = "The access token has expired. Please log in again.";
                    break;
                case ErrorCodes.InvalidToken:
                    message = "The access token is invalid.";
                    break;
                default:
                    message = "Authentication is required. Send the header 'Authorization: Bearer <token>' "
                              + "with a token from POST /api/auth/login.";
                    break;
            }

            var response = ErrorMapper.Create(request, HttpStatusCode.Unauthorized, code, message);

            // RFC 6750: tell the client which scheme is expected and why the token was refused
            response.Headers.WwwAuthenticate.Add(code == ErrorCodes.Unauthorized
                ? new AuthenticationHeaderValue("Bearer")
                : new AuthenticationHeaderValue("Bearer", "error=\"invalid_token\""));

            actionContext.Response = response;
        }
    }
}
