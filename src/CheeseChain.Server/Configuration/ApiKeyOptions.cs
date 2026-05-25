namespace CheeseChain.Server.Configuration;

/// <summary>
/// Opciones de configuración para la autenticación por API Key.
/// Se vincula con la sección "ApiKey" de appsettings.json.
/// Usada por sistemas externos que integran con CheeseChain.
/// </summary>
public class ApiKeySettings
{
    /// <summary>Clave de la sección en appsettings.json.</summary>
    public const string Section = "ApiKey";

    /// <summary>Nombre del header HTTP donde se espera la API Key. Por defecto "X-Api-Key".</summary>
    public string HeaderName { get; set; } = "X-Api-Key";

    /// <summary>Lista de API Keys válidas para sistemas externos.</summary>
    public List<string> ValidKeys { get; set; } = new();
}
