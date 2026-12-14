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

        var isSwaggerInDev = env.IsDevelopment() &&
                             context.Request.Path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase);

        headers["Content-Security-Policy"] = isSwaggerInDev
            ? "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none';"
            : "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none';";

        await next(context);
    }
}
