using CheeseChain.Server.Configuration;
using Microsoft.Extensions.Options;

namespace CheeseChain.Server.Middleware;

/// <summary>
/// Middleware que valida la API Key para rutas externas (/api/v1/external/*).
/// Las rutas públicas (/api/v1/trazabilidad/*) y las internas con JWT quedan
/// fuera de este middleware.
/// </summary>
public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiKeyMiddleware> _logger;
    private readonly ApiKeySettings _apiKeyOptions;

    /// <summary>Prefijo de ruta que requiere API Key.</summary>
    private const string ExternalRoutePrefix = "/api/v1/external";

    /// <summary>
    /// Constructor: recibe el siguiente delegado del pipeline y la configuración.
    /// </summary>
    public ApiKeyMiddleware(
        RequestDelegate next,
        ILogger<ApiKeyMiddleware> logger,
        IOptions<ApiKeySettings> apiKeyOptions)
    {
        _next = next;
        _logger = logger;
        _apiKeyOptions = apiKeyOptions.Value;
    }

    /// <summary>
    /// Ejecuta el middleware. Solo se aplica la validación a rutas externas.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        // Solo aplicar para rutas externas
        if (!context.Request.Path.StartsWithSegments(ExternalRoutePrefix))
        {
            await _next(context);
            return;
        }

        // Leer el header de API Key
        if (!context.Request.Headers.TryGetValue(_apiKeyOptions.HeaderName, out var providedKey))
        {
            _logger.LogWarning(
                "Acceso externo sin API Key desde {Ip} a {Path}",
                context.Connection.RemoteIpAddress,
                context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "API Key requerida",
                header = _apiKeyOptions.HeaderName
            });
            return;
        }

        // Validar que la key está en la lista de keys válidas
        if (!_apiKeyOptions.ValidKeys.Contains(providedKey.ToString()))
        {
            _logger.LogWarning(
                "API Key inválida desde {Ip} a {Path}",
                context.Connection.RemoteIpAddress,
                context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "API Key no válida"
            });
            return;
        }

        // Key válida — continuar pipeline
        await _next(context);
    }
}
