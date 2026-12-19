using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.ExceptionHandling;
using System.Web.Http.Filters;
using System.Web.Http.Hosting;
using System.Web.Http.Results;
using PersonalFinance.Entities.Exceptions;

namespace PersonalFinance.Api.Errors
{
    /// <summary>
    /// The one error format every endpoint returns:
    /// { "error": { "code": "INSUFFICIENT_FUNDS", "message": "...", "traceId": "..." } }
    /// </summary>
    public sealed class ErrorResponse
    {
        public ErrorBody Error { get; set; }
    }

    public sealed class ErrorBody
    {
        /// <summary>Stable, machine-readable code (see ErrorCodes).</summary>
        public string Code { get; set; }

        /// <summary>Human-readable message, safe to show to the user.</summary>
        public string Message { get; set; }

        /// <summary>Correlation id to find the request in the server log.</summary>
        public string TraceId { get; set; }
    }

    /// <summary>Maps exceptions to HTTP status codes and error bodies.</summary>
    internal static class ErrorMapper
    {
        public const int UnprocessableEntity = 422;

        public static HttpResponseMessage ToResponse(HttpRequestMessage request, Exception exception)
        {
            HttpStatusCode status;
            string code;
            string message;

            var app = exception as PersonalFinanceException;
            if (app != null)
            {
                status = StatusFor(app);
                code = app.ErrorCode;
                message = app.Message;
            }
            else
            {
                // Never leak internal details (stack traces, SQL) to the client.
                status = HttpStatusCode.InternalServerError;
                code = ErrorCodes.InternalError;
                message = "An unexpected error occurred.";
            }

            return Create(request, status, code, message);
        }

        public static HttpResponseMessage Create(HttpRequestMessage request, HttpStatusCode status, string code, string message)
        {
            return request.CreateResponse(status, new ErrorResponse
            {
                Error = new ErrorBody
                {
                    Code = code,
                    Message = message,
                    TraceId = request.GetCorrelationId().ToString()
                }
            });
        }

        internal static HttpStatusCode StatusFor(PersonalFinanceException exception)
        {
            if (exception is ValidationException) return HttpStatusCode.BadRequest;
            if (exception is UnauthorizedException) return HttpStatusCode.Unauthorized;
            if (exception is NotFoundException) return HttpStatusCode.NotFound;
            if (exception is ConflictException || exception is ConcurrencyException) return HttpStatusCode.Conflict;
            if (exception is BusinessRuleException) return (HttpStatusCode)UnprocessableEntity;

            if (exception is DataAccessException)
            {
                return exception.ErrorCode == ErrorCodes.DatabaseUnavailable
                    ? HttpStatusCode.ServiceUnavailable
                    : HttpStatusCode.InternalServerError;
            }

            return HttpStatusCode.InternalServerError;
        }

        public static bool IsServerError(Exception exception)
        {
            var app = exception as PersonalFinanceException;
            return app == null || (int)StatusFor(app) >= 500;
        }
    }

    /// <summary>Global filter: turns exceptions thrown by controllers into <see cref="ErrorResponse"/>.</summary>
    public sealed class ApiExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            context.Response = ErrorMapper.ToResponse(context.Request, context.Exception);
        }
    }

    /// <summary>
    /// Safety net for errors outside controller actions (message handlers, formatters, routing).
    /// Produces the same body as the filter.
    /// </summary>
    public sealed class GlobalExceptionHandler : ExceptionHandler
    {
        public override void Handle(ExceptionHandlerContext context)
        {
            context.Result = new ResponseMessageResult(ErrorMapper.ToResponse(context.Request, context.Exception));
        }
    }

    /// <summary>Logs server-side failures (5xx) with their trace id; client errors are not logged.</summary>
    public sealed class TraceExceptionLogger : ExceptionLogger
    {
        public override void Log(ExceptionLoggerContext context)
        {
            if (!ErrorMapper.IsServerError(context.Exception)) return;

            Trace.TraceError("[{0}] {1} {2}: {3}",
                context.Request?.GetCorrelationId(),
                context.Request?.Method,
                context.Request?.RequestUri,
                context.Exception);
        }
    }

    /// <summary>
    /// Rejects requests whose body or query could not be bound
    /// (malformed JSON, "abc" for a number, ...) before the action runs.
    /// </summary>
    public sealed class ValidateModelStateAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(HttpActionContext context)
        {
            if (context.ModelState.IsValid) return;

            var fields = context.ModelState
                .Where(e => e.Value.Errors.Count > 0)
                .Select(e => FieldName(e.Key))
                .Distinct()
                .ToArray();

            context.Response = ErrorMapper.Create(context.Request, HttpStatusCode.BadRequest,
                ErrorCodes.InvalidRequest,
                "The request could not be read. Check these fields: " + string.Join(", ", fields) + ".");
        }

        /// <summary>"request.Amount" -> "amount"</summary>
        private static string FieldName(string key)
        {
            var name = key.Contains(".") ? key.Substring(key.IndexOf('.') + 1) : key;
            return string.IsNullOrEmpty(name) ? "body" : char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }

    /// <summary>Unknown routes return the standard error body instead of the default XML/HTML.</summary>
    public sealed class NotFoundHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);

            // Controllers report missing records with NotFoundException (-> ErrorResponse);
            // any other 404 body comes from routing and is replaced.
            var objectContent = response.Content as ObjectContent;
            if (response.StatusCode == HttpStatusCode.NotFound && !(objectContent?.Value is ErrorResponse))
            {
                // Under OWIN, Web API marks unmatched requests so the host passes them on to the
                // next middleware and discards this response. We are the last stop: clear the mark.
                request.Properties.Remove(HttpPropertyKeys.NoRouteMatched);

                return ErrorMapper.Create(request, HttpStatusCode.NotFound, ErrorCodes.RouteNotFound,
                    "No endpoint matches " + request.Method + " " + request.RequestUri.AbsolutePath + ".");
            }

            return response;
        }
    }
}
