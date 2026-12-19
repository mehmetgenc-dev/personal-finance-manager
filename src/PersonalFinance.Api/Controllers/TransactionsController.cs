using System.Net;
using System.Web.Http;
using System.Web.Http.Description;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.Api.Controllers
{
    /// <summary>Income, expenses, transfers and reversals.</summary>
    [RoutePrefix("api/transactions")]
    public class TransactionsController : ApiControllerBase
    {
        private readonly ITransactionService _transactions;

        public TransactionsController(ITransactionService transactions)
        {
            _transactions = transactions;
        }

        /// <summary>Filtered, paged list (newest first).</summary>
        [HttpGet, Route("")]
        public PagedResult<Transaction> Search([FromUri] TransactionFilter filter)
        {
            return _transactions.Search(UserId, filter);
        }

        /// <summary>Returns one transaction.</summary>
        [HttpGet, Route("{id:long}", Name = "GetTransaction")]
        public Transaction GetById(long id)
        {
            return _transactions.GetById(UserId, id);
        }

        /// <summary>
        /// Posts an income or expense. When an expense pushes its category budget to
        /// WARNING or EXCEEDED, the response contains a budgetAlert (the expense is saved anyway).
        /// </summary>
        [HttpPost, Route("")]
        [ResponseType(typeof(PostTransactionResult))]
        public IHttpActionResult Post(PostTransactionRequest request)
        {
            var result = _transactions.Post(UserId, request);
            return CreatedAtRoute("GetTransaction", new { id = result.TransactionId }, result);
        }

        /// <summary>Moves money between two accounts of the same currency, atomically.</summary>
        [HttpPost, Route("transfers")]
        [ResponseType(typeof(TransferResponse))]
        public IHttpActionResult Transfer(TransferRequest request)
        {
            var reference = _transactions.Transfer(UserId, request);
            return Content(HttpStatusCode.Created, new TransferResponse { TransferRef = reference });
        }

        /// <summary>Reverses a transaction (both legs for a transfer) and restores the balances.</summary>
        [HttpPost, Route("{id:long}/reverse")]
        public IHttpActionResult Reverse(long id)
        {
            _transactions.Reverse(UserId, id);
            return StatusCode(HttpStatusCode.NoContent);
        }
    }

    public sealed class TransferResponse
    {
        /// <summary>Reference shared by the TRANSFER_OUT and TRANSFER_IN legs.</summary>
        public long TransferRef { get; set; }
    }
}
