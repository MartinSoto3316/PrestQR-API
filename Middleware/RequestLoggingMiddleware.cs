using System.Diagnostics;

namespace PrestQR_API.Middleware;

/// <summary>
/// Asigna un TraceId a cada petición (o reutiliza X-Correlation-ID si el cliente lo manda),
/// lo devuelve en la respuesta y lo incluye en cada línea de log mediante un scope.
/// Registra método, ruta, status y duración de cada petición.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
                      ?? context.TraceIdentifier;

        context.Response.Headers["X-Correlation-ID"] = traceId;

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["TraceId"] = traceId,
            ["Path"] = context.Request.Path.ToString(),
            ["Method"] = context.Request.Method
        }))
        {
            var sw = Stopwatch.StartNew();
            try
            {
                await _next(context);
            }
            finally
            {
                sw.Stop();
                _logger.LogInformation(
                    "HTTP {Method} {Path} respondió {StatusCode} en {ElapsedMs} ms",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    sw.ElapsedMilliseconds);
            }
        }
    }
}