namespace ITHelpDesk.API.Middleware;

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate next;
    private readonly IHostEnvironment env;

    public SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment env)
    {
        this.next = next;
        this.env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

        var isApiOrHub = context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ||
                         context.Request.Path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase) ||
                         context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);

        headers["Content-Security-Policy"] = isApiOrHub
            ? "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none';"
            : "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; img-src 'self' data:; connect-src 'self' https: wss:; frame-ancestors 'none';";

        await next(context);
    }
}
