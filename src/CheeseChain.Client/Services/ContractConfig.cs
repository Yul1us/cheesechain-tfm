namespace CheeseChain.Client.Services;

/// <summary>
/// Configuración del smart contract CheeseChain en Anvil local.
///
/// CUENTAS ANVIL — CheeseChain:
/// ┌─────────────────────┬──────────────────────────────────────────────┬───────────────────────────────────────────────────────────────────┐
/// │ Rol                 │ Address                                      │ Private Key                                                       │
/// ├─────────────────────┼──────────────────────────────────────────────┼───────────────────────────────────────────────────────────────────┤
/// │ Admin (deployer)    │ 0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266  │ 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80 │
/// │ Fabricante          │ 0x70997970C51812dc3A010C7d01b50e0d17dc79C8  │ 0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d │
/// │ Hub Logístico       │ 0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC  │ 0x5de4111afa1a4b94908f83103eb1f1706367c2e68ca870fc3fb9a804cdab365a │
/// │ Comercio Detallista │ 0x90F79bf6EB2c4f870365E785982E1f101E93b906  │ 0x7c852118294e51e653712a81e05800f419141751be58f605c371e15141b007a6 │
/// │ Consumer            │ Sin wallet — accede vía QR público            │ N/A                                                               │
/// └─────────────────────┴──────────────────────────────────────────────┴───────────────────────────────────────────────────────────────────┘
///
/// ⚠️  NUNCA uses estas claves en mainnet. Son cuentas de prueba públicas de Anvil.
/// </summary>
public static class ContractConfig
{
    // Red Anvil local
    public const string AnvilRpcUrl = "http://localhost:8545";
    public const int    ChainId     = 31337;
    public const string NetworkName = "Anvil Local";

    // Dirección del contrato (actualizar tras ejecutar forge script Deploy.s.sol)
    public const string ContractAddress = "0x5FbDB2315678afecb367f032d93F642f64180aa3";

    // Cuentas del proyecto
    public const string AdminAddress      = "0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266";
    public const string FabricanteAddress = "0x70997970C51812dc3A010C7d01b50e0d17dc79C8";
    public const string HubAddress        = "0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC";
    public const string RetailAddress     = "0x90F79bf6EB2c4f870365E785982E1f101E93b906";
    // Consumer: NO tiene address — accede a /trazabilidad/{id} sin MetaMask

    // ABI se carga desde wwwroot/abi/CheeseChain.json (generado por Foundry: out/CheeseChain.sol/CheeseChain.json)
    public const string AbiPath = "abi/CheeseChain.json";
}
