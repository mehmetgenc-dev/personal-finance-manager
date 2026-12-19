using System.Globalization;
using System.Security.Claims;
using System.Web.Http;
using PersonalFinance.Api.Security;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.Api.Controllers
{
    /// <summary>
    /// Base class for endpoints that act on behalf of the logged-in user.
    /// Authentication itself is global (<see cref="ApiAuthorizeAttribute"/>).
    /// </summary>
    public abstract class ApiControllerBase : ApiController
    {
        /// <summary>Id of the user in the access token ("sub" claim).</summary>
        protected long UserId
        {
            get
            {
                var value = (User as ClaimsPrincipal)?.FindFirst(TokenClaims.UserId)?.Value;

                long id;
                if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) || id <= 0)
                {
                    // Only reachable if an action is [AllowAnonymous] but still asks for the user
                    throw new UnauthorizedException("Authentication is required.");
                }

                return id;
            }
        }

        /// <summary>201 Created with a Location header pointing to the named GET route.</summary>
        protected IHttpActionResult CreatedId(string routeName, long id)
        {
            return CreatedAtRoute(routeName, new { id }, new IdResponse { Id = id });
        }
    }

    /// <summary>Body returned when a resource is created.</summary>
    public sealed class IdResponse
    {
        public long Id { get; set; }
    }
}
