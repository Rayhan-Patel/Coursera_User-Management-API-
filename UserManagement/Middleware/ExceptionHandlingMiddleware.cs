using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    public sealed class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unhandled request exception.");
                await HandleExceptionAsync(context);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context)
        {
            // Return a consistent, minimal JSON error response for auditing/clients
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var payload = new { error = "Internal server error." };

            // Ensure the response body is writable. If the current body stream is closed/disposed,
            // replace it with a fresh MemoryStream so we can write the error payload without throwing.
            try
            {
                if (context.Response.Body == null || !context.Response.Body.CanWrite)
                {
                    context.Response.Body = new System.IO.MemoryStream();
                }
            }
            catch
            {
                context.Response.Body = new System.IO.MemoryStream();
            }

            return context.Response.WriteAsJsonAsync(payload);
        }
    }
}
