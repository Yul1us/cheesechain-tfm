using CheeseChain.Shared.Models;
using CheeseChain.Shared.Enums;

namespace CheeseChain.Server.Services;

/// <summary>
/// Servicio de autenticación web3 para CheeseChain.
/// Implementa el patrón Sign-In with Ethereum (SIWE):
/// el actor demuestra ser el dueño de su wallet firmando un mensaje efímero (nonce)
/// con su clave privada en MetaMask. El servidor verifica la firma y emite un JWT.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Genera un nonce criptográficamente aleatorio vinculado a la <paramref name="wallet"/>.
    /// El nonce se almacena en caché con TTL de 5 minutos y uso único.
    /// </summary>
    /// <param name="wallet">Dirección Ethereum del actor (0x...).</param>
    /// <returns>Nonce como string hexadecimal.</returns>
    string GenerarNonce(string wallet);

    /// <summary>
    /// Verifica que la <paramref name="firma"/> fue producida por la <paramref name="wallet"/>
    /// al firmar el mensaje estándar que contiene el <paramref name="nonce"/>.
    /// Consume el nonce (no puede reutilizarse — prevención de replay attacks).
    /// </summary>
    /// <param name="wallet">Dirección Ethereum declarada por el cliente.</param>
    /// <param name="nonce">Nonce previamente emitido por <see cref="GenerarNonce"/>.</param>
    /// <param name="firma">Firma hex producida por MetaMask (eth_sign / personal_sign).</param>
    /// <returns><c>true</c> si la firma es válida y el nonce no había sido usado.</returns>
    bool VerificarFirma(string wallet, string nonce, string firma);

    /// <summary>
    /// Genera un JWT firmado con los claims del <paramref name="actor"/>.
    /// El token incluye: wallet (sub), nombre, rol y expiración configurada en appsettings.
    /// </summary>
    /// <param name="actor">Actor autenticado cuyo JWT se va a emitir.</param>
    /// <returns>JWT compacto como string.</returns>
    string GenerarToken(Actor actor);
}
