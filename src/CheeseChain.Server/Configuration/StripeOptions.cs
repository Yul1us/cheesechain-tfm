namespace CheeseChain.Server.Configuration;

/// <summary>
/// Opciones de configuración del servicio Stripe (pagos).
/// Se vincula con la sección "Stripe" de appsettings.json.
/// </summary>
public class StripeOptions
{
    /// <summary>Clave de la sección en appsettings.json.</summary>
    public const string Section = "Stripe";

    /// <summary>Clave secreta de Stripe (sk_test_... o sk_live_...).</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Clave pública de Stripe para el frontend.</summary>
    public string PublishableKey { get; set; } = string.Empty;

    /// <summary>Secreto para validar la firma de los webhooks de Stripe.</summary>
    public string WebhookSecret { get; set; } = string.Empty;
}
