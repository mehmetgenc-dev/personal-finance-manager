using System;
using System.Linq;
using System.Net.Http;
using PersonalFinance.Api.Configuration;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.Api.Infrastructure
{
    /// <summary>Works out which user a request belongs to.</summary>
    public interface IUserResolver
    {
        long Resolve(HttpRequestMessage request);
    }

    /// <summary>
    /// TEMPORARY - development only, replaced by JWT in the next step.
    /// 1. "X-User-Id: 5" header, if allowed in the settings.
    /// 2. Otherwise the demo user from the seed data (looked up once by e-mail).
    /// </summary>
    public sealed class DevelopmentUserResolver : IUserResolver
    {
        public const string UserIdHeader = "X-User-Id";

        private readonly ApiSettings _settings;
        private readonly IUserService _users;
        private readonly object _sync = new object();
        private long? _demoUserId;

        public DevelopmentUserResolver(ApiSettings settings, IUserService users)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _users = users ?? throw new ArgumentNullException(nameof(users));
        }

        public long Resolve(HttpRequestMessage request)
        {
            if (_settings.AllowUserIdHeader
                && request.Headers.TryGetValues(UserIdHeader, out var values))
            {
                long id;
                if (!long.TryParse(values.FirstOrDefault(), out id) || id <= 0)
                {
                    throw new UnauthorizedException("The " + UserIdHeader + " header must be a positive number.");
                }

                return id;
            }

            return DemoUserId();
        }

        private long DemoUserId()
        {
            if (_demoUserId.HasValue) return _demoUserId.Value;

            lock (_sync)
            {
                if (!_demoUserId.HasValue)
                {
                    _demoUserId = _users.FindIdByEmail(_settings.DemoUserEmail);
                    if (!_demoUserId.HasValue)
                    {
                        throw new UnauthorizedException(
                            "Demo user '" + _settings.DemoUserEmail + "' was not found. Run database/install.sql.");
                    }
                }

                return _demoUserId.Value;
            }
        }
    }
}
