namespace CheeseChain.Server.Configuration;

/// <summary>
/// Opciones de configuración para la autenticación JWT (JSON Web Token).
/// Se vincula con la sección "Jwt" de appsettings.json.
/// Usada por el frontend Blazor para autenticación interna.
/// </summary>
public class JwtOptions
{
    /// <summary>Clave de la sección en appsettings.json.</summary>
    public const string Section = "Jwt";

    /// <summary>
    /// Clave secreta para firmar los tokens JWT.
    /// Debe tener al menos 32 caracteres en producción.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Emisor del token (normalmente el nombre de la API).</summary>
    public string Issuer { get; set; } = "CheeseChainApi";

    /// <summary>Audiencia del token (normalmente el nombre del cliente).</summary>
    public string Audience { get; set; } = "CheeseChainClient";

    /// <summary>Minutos de validez del token. Por defecto 60 minutos.</summary>
    public int ExpirationMinutes { get; set; } = 60;
}
