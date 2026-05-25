using QRCoder;

namespace CheeseChain.Server.Services;

/// <summary>
/// Implementación del servicio QR usando la librería QRCoder.
/// Genera códigos QR apuntando a la URL pública de trazabilidad.
/// El consumidor escanea el QR → ve toda la trazabilidad sin wallet.
/// </summary>
public class QrCodeService : IQrCodeService
{
    private readonly ILogger<QrCodeService> _logger;

    /// <summary>Constructor: recibe el logger inyectado por DI.</summary>
    public QrCodeService(ILogger<QrCodeService> logger) => _logger = logger;

    /// <inheritdoc/>
    public byte[] GenerarQrPng(int loteId, string baseUrl)
    {
        var url = ConstruirUrlTrazabilidad(loteId, baseUrl);

        _logger.LogInformation("Generando QR PNG para lote {LoteId} → {Url}", loteId, url);

        // QRCodeGenerator es la fábrica; QRCode es el objeto que renderiza.
        using var generator = new QRCodeGenerator();
        using var data      = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        using var qrCode    = new PngByteQRCode(data);

        // pixelsPerModule=10 genera una imagen de ~250×250 px de alta calidad
        return qrCode.GetGraphic(10);
    }

    /// <inheritdoc/>
    public string GenerarQrBase64(int loteId, string baseUrl)
    {
        var png = GenerarQrPng(loteId, baseUrl);
        return $"data:image/png;base64,{Convert.ToBase64String(png)}";
    }

    /// <inheritdoc/>
    public string ConstruirUrlTrazabilidad(int loteId, string baseUrl)
    {
        // Normalizar baseUrl: quitar trailing slash
        var normalizedBase = baseUrl.TrimEnd('/');
        return $"{normalizedBase}/trazabilidad/{loteId}";
    }
}
