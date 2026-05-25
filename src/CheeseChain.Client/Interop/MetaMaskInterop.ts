// MetaMaskInterop.ts
// Interoperabilidad TypeScript → Blazor para MetaMask
// Compilar a wwwroot/js/metamask-interop.js
// Referenciado en index.html: <script src="js/metamask-interop.js"></script>

declare global {
    interface Window {
        ethereum?: any;
    }
}

/** Solicita conexión con MetaMask y devuelve la cuenta conectada */
export async function connectMetaMask(): Promise<string> {
    if (typeof window.ethereum === "undefined") {
        throw new Error("MetaMask no está instalado. Por favor instala MetaMask.");
    }
    const accounts: string[] = await window.ethereum.request({
        method: "eth_requestAccounts"
    });
    if (!accounts || accounts.length === 0) {
        throw new Error("No se obtuvo ninguna cuenta de MetaMask.");
    }
    return accounts[0];
}

/** Devuelve la cuenta activa sin pedir permiso (null si no está conectado) */
export async function getCurrentAccount(): Promise<string | null> {
    if (typeof window.ethereum === "undefined") return null;
    const accounts: string[] = await window.ethereum.request({
        method: "eth_accounts"
    });
    return accounts.length > 0 ? accounts[0] : null;
}

/** Verifica que la red conectada sea Anvil (Chain ID 31337) */
export async function isAnvilNetwork(): Promise<boolean> {
    if (typeof window.ethereum === "undefined") return false;
    const chainId: string = await window.ethereum.request({ method: "eth_chainId" });
    return parseInt(chainId, 16) === 31337;
}

/** Solicita a MetaMask que cambie a la red Anvil local */
export async function switchToAnvil(): Promise<void> {
    await window.ethereum.request({
        method: "wallet_addEthereumChain",
        params: [{
            chainId: "0x7A69",          // 31337 en hex
            chainName: "Anvil Local",
            rpcUrls: ["http://localhost:8545"],
            nativeCurrency: { name: "Ether", symbol: "ETH", decimals: 18 }
        }]
    });
}

/** Escucha cambios de cuenta MetaMask (registrar en OnAfterRenderAsync) */
export function onAccountChanged(dotNetRef: any): void {
    if (typeof window.ethereum === "undefined") return;
    window.ethereum.on("accountsChanged", (accounts: string[]) => {
        dotNetRef.invokeMethodAsync("OnAccountChanged", accounts[0] ?? "");
    });
}

/** Firma un mensaje simple con la cuenta conectada (para auth) */
export async function signMessage(account: string, message: string): Promise<string> {
    const signature: string = await window.ethereum.request({
        method: "personal_sign",
        params: [message, account]
    });
    return signature;
}
