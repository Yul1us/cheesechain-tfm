using CheeseChain.Shared.Enums;

namespace CheeseChain.Shared.Models;

public class LoteQueso
{
    public int Id { get; set; }
    public string FabricanteAddress { get; set; } = string.Empty;
    public string TipoQueso { get; set; } = string.Empty;         // "Manchego Curado DOP"
    public string DenominacionOrigen { get; set; } = string.Empty;
    public DateTime FechaElaboracion { get; set; }
    public DateTime FechaInicioMaduracion { get; set; }
    public DateTime FechaCaducidad { get; set; }
    public int CantidadGramos { get; set; }                       // Peso total en gramos
    public int NumUnidades { get; set; }
    public double TemperaturaMinRequerida { get; set; }           // °C
    public double TemperaturaMaxRequerida { get; set; }           // °C
    public int HumedadMinRequerida { get; set; }                  // %
    public int HumedadMaxRequerida { get; set; }                  // %
    public string IpfsMetadataHash { get; set; } = string.Empty; // CID Pinata
    public string QrUrl { get; set; } = string.Empty;            // /trazabilidad/{id}
    public LoteStatus Status { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public int UnidadesVendidas { get; set; }          // Unidades vendidas vía Stripe
    public List<Checkpoint> Checkpoints { get; set; } = new();
}
