using System.ComponentModel.DataAnnotations;

namespace CheeseChain.Shared.DTOs;

/// <summary>
/// DTO para la creación de un nuevo lote de queso.
/// El Fabricante lo envía; el backend llama al contrato y guarda en PostgreSQL.
/// </summary>
public class CrearLoteDto
{
    /// <summary>Tipo de queso (ej: "Manchego Curado DOP", "Idiazábal Ahumado").</summary>
    [Required(ErrorMessage = "El tipo de queso es obligatorio")]
    [StringLength(200, ErrorMessage = "Máximo 200 caracteres")]
    public string TipoQueso { get; set; } = string.Empty;

    /// <summary>Denominación de Origen Protegida o Indicación Geográfica.</summary>
    [StringLength(200, ErrorMessage = "Máximo 200 caracteres")]
    public string DenominacionOrigen { get; set; } = string.Empty;

    /// <summary>Fecha de elaboración del lote.</summary>
    [Required(ErrorMessage = "La fecha de elaboración es obligatoria")]
    public DateTime FechaElaboracion { get; set; }

    /// <summary>Fecha de inicio del período de maduración.</summary>
    [Required(ErrorMessage = "La fecha de inicio de maduración es obligatoria")]
    public DateTime FechaInicioMaduracion { get; set; }

    /// <summary>Fecha de caducidad del lote.</summary>
    [Required(ErrorMessage = "La fecha de caducidad es obligatoria")]
    public DateTime FechaCaducidad { get; set; }

    /// <summary>Peso total del lote en gramos.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que 0")]
    public int CantidadGramos { get; set; }

    /// <summary>Número de unidades (piezas) del lote.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "El número de unidades debe ser mayor que 0")]
    public int NumUnidades { get; set; }

    /// <summary>Temperatura mínima requerida para el transporte (°C).</summary>
    public double TemperaturaMinRequerida { get; set; }

    /// <summary>Temperatura máxima requerida para el transporte (°C).</summary>
    public double TemperaturaMaxRequerida { get; set; }

    /// <summary>Humedad mínima requerida (%).</summary>
    [Range(0, 100, ErrorMessage = "La humedad debe estar entre 0 y 100")]
    public int HumedadMinRequerida { get; set; }

    /// <summary>Humedad máxima requerida (%).</summary>
    [Range(0, 100, ErrorMessage = "La humedad debe estar entre 0 y 100")]
    public int HumedadMaxRequerida { get; set; }

    /// <summary>
    /// CID de IPFS (Pinata) con los metadatos del queso (foto, certificados, etc.).
    /// Puede estar vacío si los documentos se suben en un paso posterior.
    /// </summary>
    public string IpfsMetadataHash { get; set; } = string.Empty;
}
