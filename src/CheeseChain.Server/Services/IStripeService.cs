namespace CheeseChain.Server.Services;

/// <summary>
/// Servicio de pagos con Stripe.
/// En CheeseChain se usa para el pago en TOKEN (compra de lotes en el comercio).
/// </summary>
public interface IStripeService
{
    /// <summary>
    /// Crea una sesión de checkout de Stripe para el pago de un lote.
    /// </summary>
    /// <param name="loteId">ID del lote que se va a comprar.</param>
    /// <param name="nombreProducto">Nombre descriptivo del producto.</param>
    /// <param name="precioCentimos">Precio en céntimos de euro (ej: 1500 = 15,00 €).</param>
    /// <param name="cantidad">Número de unidades.</param>
    /// <param name="successUrl">URL de redirección en caso de pago exitoso.</param>
    /// <param name="cancelUrl">URL de redirección en caso de cancelación.</param>
    /// <returns>URL de checkout de Stripe donde redirigir al usuario.</returns>
    Task<string> CrearSesionCheckoutAsync(
        int loteId,
        string nombreProducto,
        long precioCentimos,
        int cantidad,
        string successUrl,
        string cancelUrl);

    /// <summary>
    /// Crea un PaymentIntent de Stripe para cobrar el importe indicado.
    /// El cliente confirmará el pago con Stripe.js usando el ClientSecret devuelto.
    /// </summary>
    /// <param name="importeCentimos">Importe en céntimos de euro (ej: 1500 = 15,00 €).</param>
    /// <param name="descripcion">Descripción visible en el dashboard de Stripe.</param>
    /// <param name="loteId">ID del lote — se guarda como metadata.</param>
    /// <returns>Tupla con ClientSecret (para el frontend) y PaymentIntentId.</returns>
    Task<(string ClientSecret, string PaymentIntentId)> CrearPaymentIntentAsync(
        long importeCentimos,
        string descripcion,
        int loteId);

    /// <summary>
    /// Verifica y procesa un webhook de Stripe (ej: payment.succeeded).
    /// Valida la firma del webhook para garantizar que viene de Stripe.
    /// </summary>
    /// <param name="payload">Cuerpo raw del request del webhook.</param>
    /// <param name="stripeSignature">Valor del header Stripe-Signature.</param>
    /// <returns>Tipo de evento recibido (ej: "checkout.session.completed").</returns>
    Task<string> ProcesarWebhookAsync(string payload, string stripeSignature);
}
