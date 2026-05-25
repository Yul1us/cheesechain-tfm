namespace CheeseChain.Shared.DTOs;

/// <summary>
/// DTO para la página pública de trazabilidad (acceso QR sin wallet).
/// Este objeto es lo que devuelve la API al Consumer cuando escanea el QR.
/// </summary>
public class TrazabilidadPublicaDto
{
    public int LoteId { get; set; }
    public string TipoQueso { get; set; } = string.Empty;
    public string DenominacionOrigen { get; set; } = string.Empty;
    public string FabricanteNombre { get; set; } = string.Empty;
    public string FabricanteUbicacion { get; set; } = string.Empty;
    public DateTime FechaElaboracion { get; set; }
    public DateTime FechaInicioMaduracion { get; set; }
    public DateTime FechaCaducidad { get; set; }
    public int CantidadGramos { get; set; }
    public int NumUnidades { get; set; }
    public double TemperaturaMinRequerida { get; set; }
    public double TemperaturaMaxRequerida { get; set; }
    public int HumedadMinRequerida { get; set; }
    public int HumedadMaxRequerida { get; set; }
    public string IpfsMetadataHash { get; set; } = string.Empty; // Para mostrar foto y docs
    public string EstadoActual { get; set; } = string.Empty;
    public bool TienAlertaCadenaFrio { get; set; }
    public int UnidadesVendidas { get; set; }          // Unidades vendidas vía Stripe
    public List<CheckpointPublicoDto> Checkpoints { get; set; } = new();
}

/// <summary>
/// Checkpoint simplificado para mostrar en la página pública del consumidor.
/// </summary>
public class CheckpointPublicoDto
{
    public string TipoCheckpoint { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public string UbicacionNombre { get; set; } = string.Empty;
    public double Temperatura { get; set; }
    public int Humedad { get; set; }
    public bool AlertaCadenaFrio { get; set; }
    public string ActorNombre { get; set; } = string.Empty;
    public string TipoActor { get; set; } = string.Empty; // "Fabricante" | "Hub" | "Comercio"
}
