using CheeseChain.Server.Configuration;
using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Endpoints de Stripe para el flujo de pago en transferencias de lotes.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class StripeController : ControllerBase
{
    private readonly IStripeService _stripe;
    private readonly StripeOptions  _options;
    private readonly ILogger<StripeController> _logger;

    /// <summary>Constructor.</summary>
    public StripeController(
        IStripeService stripe,
        IOptions<StripeOptions> options,
        ILogger<StripeController> logger)
    {
        _stripe  = stripe;
        _options = options.Value;
        _logger  = logger;
    }

    // ── GET /api/v1/stripe/config ────────────────────────────────────────────

    /// <summary>
    /// Devuelve la Publishable Key de Stripe para inicializar Stripe.js en el cliente.
    /// La Secret Key nunca se expone al frontend.
    /// </summary>
    /// <response code="200">Publishable Key de Stripe.</response>
    [HttpGet("config")]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    public IActionResult GetConfig()
    {
        return Ok(ApiResponseDto<object>.Ok(
            new { publishableKey = _options.PublishableKey },
            "Configuración Stripe OK"));
    }

    // ── POST /api/v1/stripe/checkout-session ────────────────────────────────
    // Público (AllowAnonymous): lo llaman los consumidores desde /trazabilidad/{id}

    /// <summary>
    /// Crea una sesión de Stripe Checkout para la compra directa al consumidor.
    /// No requiere autenticación — es el flujo del QR público.
    /// Stripe redirige al usuario a su página de pago y luego devuelve al successUrl.
    /// </summary>
    /// <param name="dto">Datos del checkout.</param>
    /// <returns>URL de la sesión de Stripe Checkout.</returns>
    /// <response code="200">URL de checkout generada.</response>
    /// <response code="502">Error al comunicarse con Stripe.</response>
    [HttpPost("checkout-session")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CrearCheckoutSessionDto dto)
    {
        try
        {
            // Incluir cantidad en successUrl para registrar el stock vendido al volver
            var successUrl = $"{dto.BaseUrl}/trazabilidad/{dto.LoteId}?pago=ok&cantidad={dto.Cantidad}";
            var cancelUrl  = $"{dto.BaseUrl}/trazabilidad/{dto.LoteId}?pago=cancelado";

            var checkoutUrl = await _stripe.CrearSesionCheckoutAsync(
                dto.LoteId,
                dto.NombreProducto,
                dto.ImporteCentimos,
                dto.Cantidad,
                successUrl,
                cancelUrl);

            _logger.LogInformation(
                "Checkout Session creada para lote {LoteId} — {Importe} céntimos (consumidor)",
                dto.LoteId, dto.ImporteCentimos);

            return Ok(ApiResponseDto<object>.Ok(
                new { checkoutUrl },
                "Sesión de checkout creada."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando Checkout Session en Stripe: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status502BadGateway,
                ApiResponseDto.Fail($"Error al conectar con Stripe: {ex.Message}"));
        }
    }

    // ── POST /api/v1/stripe/payment-intent ───────────────────────────────────

    /// <summary>
    /// Crea un PaymentIntent de Stripe para el pago de una transferencia de lote.
    /// El frontend usará el <c>clientSecret</c> devuelto para confirmar el pago con Stripe.js.
    /// </summary>
    /// <param name="dto">Datos del pago.</param>
    /// <returns>ClientSecret y PaymentIntentId.</returns>
    /// <response code="200">PaymentIntent creado correctamente.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="502">Error al comunicarse con Stripe.</response>
    [HttpPost("payment-intent")]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> CreatePaymentIntent([FromBody] CrearPaymentIntentDto dto)
    {
        if (dto.ImporteCentimos <= 0)
            return BadRequest(ApiResponseDto.Fail("El importe debe ser mayor que cero."));

        try
        {
            var (clientSecret, paymentIntentId) = await _stripe.CrearPaymentIntentAsync(
                dto.ImporteCentimos,
                dto.Descripcion,
                dto.LoteId);

            _logger.LogInformation(
                "PaymentIntent {PiId} creado para lote {LoteId} — {Importe} céntimos",
                paymentIntentId, dto.LoteId, dto.ImporteCentimos);

            return Ok(ApiResponseDto<object>.Ok(
                new { clientSecret, paymentIntentId },
                "PaymentIntent creado."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando PaymentIntent en Stripe: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status502BadGateway,
                ApiResponseDto.Fail($"Error al conectar con Stripe: {ex.Message}"));
        }
    }
}
