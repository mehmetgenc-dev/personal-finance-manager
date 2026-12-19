using System.Collections.Generic;
using System.Web.Http;
using System.Web.Http.Description;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Controllers
{
    /// <summary>Cash, bank, credit card and savings accounts.</summary>
    [RoutePrefix("api/accounts")]
    public class AccountsController : ApiControllerBase
    {
        private readonly IAccountService _accounts;

        public AccountsController(IAccountService accounts)
        {
            _accounts = accounts;
        }

        /// <summary>Lists the user's accounts.</summary>
        /// <param name="includeInactive">Also return closed accounts.</param>
        [HttpGet, Route("")]
        public IReadOnlyList<Account> GetAll(bool includeInactive = false)
        {
            return _accounts.GetAll(UserId, includeInactive);
        }

        /// <summary>Returns one account.</summary>
        [HttpGet, Route("{id:long}", Name = "GetAccount")]
        public Account GetById(long id)
        {
            return _accounts.GetById(UserId, id);
        }

        /// <summary>Opens a new account. A positive opening balance is booked as an OPENING transaction.</summary>
        [HttpPost, Route("")]
        [ResponseType(typeof(IdResponse))]
        public IHttpActionResult Create(CreateAccountRequest request)
        {
            return CreatedId("GetAccount", _accounts.Create(UserId, request));
        }

        /// <summary>Renames the account or changes a credit card limit.</summary>
        [HttpPut, Route("{id:long}")]
        public IHttpActionResult Update(long id, UpdateAccountRequest request)
        {
            _accounts.Update(UserId, id, request);
            return StatusCode(System.Net.HttpStatusCode.NoContent);
        }

        /// <summary>Closes the account. Only possible when the balance is exactly zero.</summary>
        [HttpPost, Route("{id:long}/close")]
        public IHttpActionResult Close(long id)
        {
            _accounts.Close(UserId, id);
            return StatusCode(System.Net.HttpStatusCode.NoContent);
        }
    }
}
