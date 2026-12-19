using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PersonalFinance.Api.Configuration;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Models;

namespace PersonalFinance.Api.Security
{
    /// <summary>Issues and validates the API's access tokens (JWT, HMAC-SHA256).</summary>
    public interface ITokenService
    {
        AccessToken Issue(UserProfile user);

        Task<TokenCheck> ValidateAsync(string token);
    }

    /// <summary>A signed access token and when it expires.</summary>
    public sealed class AccessToken
    {
        public string Token { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    /// <summary>Result of validating a token.</summary>
    public sealed class TokenCheck
    {
        public ClaimsPrincipal Principal { get; set; }

        /// <summary>Null when valid, otherwise INVALID_TOKEN or TOKEN_EXPIRED.</summary>
        public string ErrorCode { get; set; }

        public bool IsValid => Principal != null;
    }

    /// <summary>Claim names used in the tokens (registered JWT claims).</summary>
    public static class TokenClaims
    {
        public const string UserId = JwtRegisteredClaimNames.Sub;
        public const string Email = JwtRegisteredClaimNames.Email;
        public const string Name = JwtRegisteredClaimNames.Name;
    }

    public sealed class JwtTokenService : ITokenService
    {
        private readonly ApiSettings _settings;
        private readonly Func<DateTime> _utcNow;
        private readonly SymmetricSecurityKey _key;
        private readonly JsonWebTokenHandler _handler = new JsonWebTokenHandler();
        private readonly TokenValidationParameters _validation;

        public JwtTokenService(ApiSettings settings) : this(settings, () => DateTime.UtcNow) { }

        /// <param name="settings">Signing key, issuer, audience and lifetime.</param>
        /// <param name="utcNow">Clock used when issuing tokens (tests issue already-expired tokens).</param>
        public JwtTokenService(ApiSettings settings, Func<DateTime> utcNow)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));

            if (string.IsNullOrEmpty(settings.JwtSecret) || settings.JwtSecret.Length < ApiSettings.MinJwtSecretLength)
            {
                throw new InvalidOperationException(
                    "The JWT signing key must be at least " + ApiSettings.MinJwtSecretLength + " characters long.");
            }

            _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.JwtSecret));
            _validation = new TokenValidationParameters
            {
                ValidIssuer = settings.JwtIssuer,
                ValidAudience = settings.JwtAudience,
                IssuerSigningKey = _key,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = TokenClaims.Name
            };
        }

        public AccessToken Issue(UserProfile user)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));

            var now = _utcNow();
            var expires = now.Add(_settings.TokenLifetime);

            var token = _handler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = _settings.JwtIssuer,
                Audience = _settings.JwtAudience,
                IssuedAt = now,
                NotBefore = now,
                Expires = expires,
                SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
                Claims = new Dictionary<string, object>
                {
                    [TokenClaims.UserId] = user.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [TokenClaims.Email] = user.Email,
                    [TokenClaims.Name] = user.FullName,
                    [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N")
                }
            });

            return new AccessToken { Token = token, ExpiresAtUtc = expires };
        }

        public async Task<TokenCheck> ValidateAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return new TokenCheck { ErrorCode = ErrorCodes.InvalidToken };
            }

            var result = await _handler.ValidateTokenAsync(token, _validation).ConfigureAwait(false);

            if (!result.IsValid || result.ClaimsIdentity == null || !HasUserId(result.ClaimsIdentity))
            {
                return new TokenCheck
                {
                    ErrorCode = result.Exception is SecurityTokenExpiredException
                        ? ErrorCodes.TokenExpired
                        : ErrorCodes.InvalidToken
                };
            }

            return new TokenCheck { Principal = new ClaimsPrincipal(result.ClaimsIdentity) };
        }

        private static bool HasUserId(ClaimsIdentity identity)
        {
            long id;
            return long.TryParse(identity.FindFirst(TokenClaims.UserId)?.Value, out id) && id > 0;
        }
    }
}
