namespace CheeseChain.Server.Configuration;

/// <summary>
/// Opciones de configuración de la blockchain Ethereum / Anvil.
/// Se vincula con la sección "Blockchain" de appsettings.json.
/// </summary>
public class BlockchainOptions
{
    /// <summary>Clave de la sección en appsettings.json.</summary>
    public const string Section = "Blockchain";

    /// <summary>URL RPC del nodo Ethereum (Anvil en local: http://localhost:8545).</summary>
    public string AnvilRpcUrl { get; set; } = string.Empty;

    /// <summary>Chain ID de la red (Anvil local = 31337).</summary>
    public int ChainId { get; set; }

    /// <summary>Dirección del contrato CheeseChain desplegado.</summary>
    public string ContractAddress { get; set; } = string.Empty;

    /// <summary>Dirección Ethereum del administrador del contrato.</summary>
    public string AdminAddress { get; set; } = string.Empty;
}
