using System.Net.Http;
using System.Web.Http;
using PersonalFinance.Api.Infrastructure;

namespace PersonalFinance.Api.Controllers
{
    public abstract class ApiControllerBase : ApiController
    {
        private const string UserIdKey = "pfm.userId";

        /// <summary>Id of the user making the request (resolved once per request).</summary>
        protected long UserId
        {
            get
            {
                object cached;
                if (Request.Properties.TryGetValue(UserIdKey, out cached))
                {
                    return (long)cached;
                }

                var resolver = (IUserResolver)Request.GetDependencyScope().GetService(typeof(IUserResolver));
                var id = resolver.Resolve(Request);
                Request.Properties[UserIdKey] = id;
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
