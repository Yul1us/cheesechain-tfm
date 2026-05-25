using System.ComponentModel.DataAnnotations;

namespace CheeseChain.Shared.DTOs;

/// <summary>
/// DTO para iniciar una transferencia de custodia de un lote entre actores.
/// Flujo permitido: Fabricante → Hub Logístico → Comercio Detallista.
/// El contrato valida que la dirección del remitente corresponde al actor autenticado.
/// </summary>
public class CrearTransferenciaDto
{
    /// <summary>ID del lote que se va a transferir.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "El ID del lote debe ser válido")]
    public int LoteId { get; set; }

    /// <summary>
    /// Dirección Ethereum del actor receptor de la transferencia.
    /// Debe ser un actor aprobado en el contrato.
    /// </summary>
    [Required(ErrorMessage = "La dirección del receptor es obligatoria")]
    [StringLength(42, MinimumLength = 42, ErrorMessage = "Debe ser una dirección Ethereum válida (42 chars)")]
    public string ToAddress { get; set; } = string.Empty;
}

/// <summary>
/// DTO para crear una sesión Stripe Checkout desde la página pública del consumidor.
/// No requiere autenticación.
/// </summary>
public class CrearCheckoutSessionDto
{
    /// <summary>ID del lote que se quiere comprar.</summary>
    public int LoteId { get; set; }

    /// <summary>Nombre del producto visible en la página de Stripe.</summary>
    public string NombreProducto { get; set; } = string.Empty;

    /// <summary>Importe en céntimos de euro (ej: 1500 = 15,00 €).</summary>
    public long ImporteCentimos { get; set; }

    /// <summary>Número de unidades.</summary>
    public int Cantidad { get; set; }

    /// <summary>Base URL del frontend para construir successUrl y cancelUrl.</summary>
    public string BaseUrl { get; set; } = string.Empty;
}

/// <summary>
/// DTO para crear un PaymentIntent de Stripe antes de confirmar una transferencia.
/// </summary>
public class CrearPaymentIntentDto
{
    /// <summary>Importe total en céntimos de euro (ej: 1500 = 15,00 €).</summary>
    [Range(1, long.MaxValue, ErrorMessage = "El importe debe ser mayor que cero")]
    public long ImporteCentimos { get; set; }

    /// <summary>Descripción visible en el dashboard de Stripe.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>ID del lote — se guarda como metadata del PaymentIntent.</summary>
    public int LoteId { get; set; }
}

/// <summary>
/// DTO para registrar la venta de unidades de un lote vía Stripe Checkout.
/// Lo llama el frontend después de que Stripe redirige al successUrl.
/// </summary>
public class RegistrarVentaDto
{
    /// <summary>Número de unidades compradas.</summary>
    public int Cantidad { get; set; }
}

/// <summary>
/// DTO para responder a una transferencia pendiente (aceptar o rechazar).
/// Lo envía el actor receptor. El ID de la transferencia viene en la URL.
/// </summary>
public class ResponderTransferenciaDto
{
    /// <summary>
    /// <c>true</c> = aceptar la transferencia; <c>false</c> = rechazar.
    /// </summary>
    public bool Aceptar { get; set; }
}
