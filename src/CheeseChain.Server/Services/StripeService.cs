using CheeseChain.Server.Configuration;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace CheeseChain.Server.Services;

/// <summary>
/// Implementación del servicio de pagos usando el SDK oficial de Stripe.
/// Configurado con la clave secreta de Stripe en el constructor.
/// </summary>
public class StripeService : IStripeService
{
    private readonly StripeOptions _options;
    private readonly ILogger<StripeService> _logger;

    /// <summary>
    /// Constructor: configura el SDK de Stripe con la clave secreta.
    /// </summary>
    public StripeService(
        IOptions<StripeOptions> options,
        ILogger<StripeService> logger)
    {
        _options = options.Value;
        _logger  = logger;

        // Establecer la API key de Stripe a nivel global del SDK
        StripeConfiguration.ApiKey = _options.SecretKey;
    }

    /// <inheritdoc/>
    public async Task<(string ClientSecret, string PaymentIntentId)> CrearPaymentIntentAsync(
        long importeCentimos,
        string descripcion,
        int loteId)
    {
        _logger.LogInformation(
            "Creando PaymentIntent para lote {LoteId} — {Importe} céntimos",
            loteId, importeCentimos);

        var options = new PaymentIntentCreateOptions
        {
            Amount      = importeCentimos,
            Currency    = "eur",
            Description = descripcion,
            Metadata    = new Dictionary<string, string>
            {
                ["lote_id"] = loteId.ToString(),
                ["source"]  = "CheeseChain"
            },
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true
            }
        };

        var service = new PaymentIntentService();
        var intent  = await service.CreateAsync(options);

        _logger.LogInformation("PaymentIntent creado: {Id}", intent.Id);
        return (intent.ClientSecret, intent.Id);
    }

    /// <inheritdoc/>
    public async Task<string> CrearSesionCheckoutAsync(
        int loteId,
        string nombreProducto,
        long precioCentimos,
        int cantidad,
        string successUrl,
        string cancelUrl)
    {
        _logger.LogInformation(
            "Creando sesión Stripe para lote {LoteId} — {Nombre} ({Precio} céntimos)",
            loteId, nombreProducto, precioCentimos);

        var options = new SessionCreateOptions
        {
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<SessionLineItemOptions>
            {
                new()
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency    = "eur",
                        UnitAmount  = precioCentimos,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name        = nombreProducto,
                            Description = $"Lote #{loteId} — CheeseChain Trazabilidad"
                        }
                    },
                    Quantity = cantidad
                }
            },
            Mode       = "payment",
            SuccessUrl = successUrl,
            CancelUrl  = cancelUrl,
            Metadata   = new Dictionary<string, string> { ["lote_id"] = loteId.ToString() }
        };

        var service = new SessionService();
        var session = await service.CreateAsync(options);

        _logger.LogInformation("Sesión Stripe creada: {SessionId}", session.Id);
        return session.Url;
    }

    /// <inheritdoc/>
    public Task<string> ProcesarWebhookAsync(string payload, string stripeSignature)
    {
        try
        {
            // Validar la firma del webhook — esto garantiza que viene de Stripe
            var stripeEvent = EventUtility.ConstructEvent(
                payload,
                stripeSignature,
                _options.WebhookSecret);

            _logger.LogInformation("Webhook Stripe recibido: {EventType}", stripeEvent.Type);

            // Aquí se pueden agregar handlers para distintos eventos:
            // "checkout.session.completed" → marcar lote como vendido
            // "payment_intent.payment_failed" → notificar error

            return Task.FromResult(stripeEvent.Type);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Error al procesar webhook de Stripe");
            throw;
        }
    }
}
