using System.Collections.Generic;
using System.Net;
using System.Web.Http;
using System.Web.Http.Description;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Controllers
{
    /// <summary>Income and expense categories (system categories plus the user's own).</summary>
    [RoutePrefix("api/categories")]
    public class CategoriesController : ApiControllerBase
    {
        private readonly ICategoryService _categories;

        public CategoriesController(ICategoryService categories)
        {
            _categories = categories;
        }

        /// <summary>Lists active categories.</summary>
        /// <param name="type">Income or Expense; empty returns both.</param>
        [HttpGet, Route("")]
        public IReadOnlyList<Category> GetAll(CategoryType? type = null)
        {
            return _categories.GetAll(UserId, type);
        }

        /// <summary>Creates a user-defined category.</summary>
        [HttpPost, Route("")]
        [ResponseType(typeof(IdResponse))]
        public IHttpActionResult Create(CreateCategoryRequest request)
        {
            var id = _categories.Create(UserId, request);
            return Created(new System.Uri(Request.RequestUri, "/api/categories/" + id), new IdResponse { Id = id });
        }

        /// <summary>Deactivates a user-defined category. System categories cannot be removed.</summary>
        [HttpDelete, Route("{id:long}")]
        public IHttpActionResult Deactivate(long id)
        {
            _categories.Deactivate(UserId, id);
            return StatusCode(HttpStatusCode.NoContent);
        }
    }
}
