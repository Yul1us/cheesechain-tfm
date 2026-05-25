namespace CheeseChain.Shared.Models;

public class Checkpoint
{
    public int Id { get; set; }
    public int LoteId { get; set; }
    public string ActorAddress { get; set; } = string.Empty;
    public string ActorNombre { get; set; } = string.Empty;
    // "Fabricacion" | "SalidaFabrica" | "LlegadaHub" | "SalidaHub" | "LlegadaComercio" | "EnVenta"
    public string TipoCheckpoint { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public string UbicacionNombre { get; set; } = string.Empty;
    public double Temperatura { get; set; }   // °C
    public int Humedad { get; set; }          // %
    public bool AlertaCadenaFrio { get; set; }
    public string Notas { get; set; } = string.Empty;
}
