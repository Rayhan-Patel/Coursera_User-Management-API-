using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    public sealed class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

        public RequestResponseLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // =========================
            // SKIP SWAGGER / HEALTH
            // =========================
            if (context.Request.Path.StartsWithSegments("/swagger") ||
                context.Request.Path.StartsWithSegments("/health"))
            {
                await _next(context);
                return;
            }

            // =========================
            // READ REQUEST BODY
            // =========================
            context.Request.EnableBuffering();

            var requestBody = await ReadRequestBodyAsync(context.Request);

            _logger.LogInformation(
                "Incoming {Method} {Path}{Query} from {IP} Body: {Body}",
                context.Request.Method,
                context.Request.Path,
                context.Request.QueryString,
                context.Connection.RemoteIpAddress,
                requestBody
            );

            // =========================
            // CAPTURE RESPONSE
            // =========================
            var originalBody = context.Response.Body;

            await using var memoryStream = new MemoryStream();
            context.Response.Body = memoryStream;

            try
            {
                await _next(context);

                memoryStream.Seek(0, SeekOrigin.Begin);
                var responseText = await new StreamReader(memoryStream).ReadToEndAsync();

                _logger.LogInformation(
                    "Response {StatusCode} ContentType: {ContentType} Body: {Body}",
                    context.Response.StatusCode,
                    context.Response.ContentType,
                    Truncate(responseText, 4096)
                );

                memoryStream.Seek(0, SeekOrigin.Begin);
                await memoryStream.CopyToAsync(originalBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in request pipeline");
                throw;
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        }

        // =========================
        // SAFE REQUEST READER
        // =========================
        private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
        {
            request.Body.Seek(0, SeekOrigin.Begin);

            using var reader = new StreamReader(
                request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                leaveOpen: true);

            var body = await reader.ReadToEndAsync();

            request.Body.Seek(0, SeekOrigin.Begin);

            return string.IsNullOrWhiteSpace(body)
                ? "<empty>"
                : Truncate(body, 4096);
        }

        private static string Truncate(string text, int maxLength)
        {
            return text.Length <= maxLength
                ? text
                : text[..maxLength] + "...(truncated)";
        }
    }
}