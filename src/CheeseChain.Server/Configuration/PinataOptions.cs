namespace CheeseChain.Server.Configuration;

/// <summary>
/// Opciones de configuración del servicio Pinata (almacenamiento IPFS).
/// Se vincula con la sección "Pinata" de appsettings.json.
/// </summary>
public class PinataOptions
{
    /// <summary>Clave de la sección en appsettings.json.</summary>
    public const string Section = "Pinata";

    /// <summary>API Key de Pinata para autenticar las subidas a IPFS.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>API Secret Key de Pinata.</summary>
    public string SecretApiKey { get; set; } = string.Empty;

    /// <summary>URL base del gateway de Pinata para recuperar archivos IPFS.</summary>
    public string GatewayUrl { get; set; } = "https://gateway.pinata.cloud/ipfs/";
}
