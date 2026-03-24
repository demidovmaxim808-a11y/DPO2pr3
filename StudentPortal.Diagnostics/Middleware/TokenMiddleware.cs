namespace StudentPortal.Diagnostics.Middleware;

public class TokenMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _expectedToken;

    public TokenMiddleware(RequestDelegate next, string expectedToken)
    {
        _next = next;
        _expectedToken = expectedToken;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Query.TryGetValue("token", out var token) || token != _expectedToken)
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsync("Invalid or missing token.");
            return;
        }

        await _next(context);
    }
}