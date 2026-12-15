using Microsoft.AspNetCore.Diagnostics;

namespace OnlineStore.Api.ErrorHandling;

// Maps exceptions from the domain and application layers to HTTP problem responses.
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            BadHttpRequestException badRequest => (badRequest.StatusCode, "Invalid request"),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Operation conflicts with the current state"),
            _ => (0, string.Empty)
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = GetMessage(exception) }
        });
    }

    private static string GetMessage(Exception exception) =>
        exception is ArgumentException { ParamName: { } paramName }
            ? exception.Message.Replace($" (Parameter '{paramName}')", string.Empty)
            : exception.Message;
}
