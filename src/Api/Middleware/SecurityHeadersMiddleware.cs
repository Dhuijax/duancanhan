using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace OKX.Cosmos.Api.Middleware
{
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Add security headers
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

            await _next(context);

            // Ensure API responses have correct content-type
            if (context.Request.Path.StartsWithSegments("/api") && 
                context.Response.StatusCode >= 200 && 
                context.Response.StatusCode < 300 &&
                !context.Response.Headers.ContainsKey("Content-Type"))
            {
                context.Response.Headers["Content-Type"] = "application/json; charset=utf-8";
            }
        }
    }
}