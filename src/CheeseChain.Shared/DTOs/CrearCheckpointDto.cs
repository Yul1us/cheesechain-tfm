using System.ComponentModel.DataAnnotations;

namespace CheeseChain.Shared.DTOs;

/// <summary>
/// DTO para registrar un nuevo checkpoint de trazabilidad en un lote.
/// Lo envía el actor correspondiente (Fabricante, Hub o Comercio).
/// El contrato registra el checkpoint on-chain y la API lo guarda en PostgreSQL.
/// </summary>
public class CrearCheckpointDto
{
    /// <summary>ID del lote al que pertenece este checkpoint.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "El ID del lote debe ser válido")]
    public int LoteId { get; set; }

    /// <summary>
    /// Tipo de checkpoint que describe el evento en la cadena logística.
    /// Valores válidos: "Fabricacion", "SalidaFabrica", "LlegadaHub",
    /// "SalidaHub", "LlegadaComercio", "EnVenta".
    /// </summary>
    [Required(ErrorMessage = "El tipo de checkpoint es obligatorio")]
    [StringLength(50, ErrorMessage = "Máximo 50 caracteres")]
    public string TipoCheckpoint { get; set; } = string.Empty;

    /// <summary>Latitud GPS donde ocurre el checkpoint (ej: 40.416775).</summary>
    [Range(-90.0, 90.0, ErrorMessage = "Latitud fuera de rango")]
    public double Latitud { get; set; }

    /// <summary>Longitud GPS donde ocurre el checkpoint (ej: -3.703790).</summary>
    [Range(-180.0, 180.0, ErrorMessage = "Longitud fuera de rango")]
    public double Longitud { get; set; }

    /// <summary>Nombre descriptivo de la ubicación (ej: "Almacén Madrid Norte").</summary>
    [StringLength(300, ErrorMessage = "Máximo 300 caracteres")]
    public string UbicacionNombre { get; set; } = string.Empty;

    /// <summary>
    /// Temperatura registrada en el momento del checkpoint (°C).
    /// Se compara contra los límites del lote para detectar alertas de cadena de frío.
    /// </summary>
    public double Temperatura { get; set; }

    /// <summary>Humedad relativa registrada (%).</summary>
    [Range(0, 100, ErrorMessage = "La humedad debe estar entre 0 y 100")]
    public int Humedad { get; set; }

    /// <summary>Notas o comentarios adicionales del actor.</summary>
    [StringLength(1000, ErrorMessage = "Máximo 1000 caracteres")]
    public string Notas { get; set; } = string.Empty;

    /// <summary>
    /// Fecha y hora real del evento logístico.
    /// Si se omite o es null, el backend usa la hora actual (NOW()).
    /// Permite registrar checkpoints retroactivos con la fecha correcta.
    /// </summary>
    public DateTime? FechaEvento { get; set; }
}
