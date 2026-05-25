using CheeseChain.Shared.Enums;

namespace CheeseChain.Shared.Models;

public class Actor
{
    public int Id { get; set; }
    public string Address { get; set; } = string.Empty;  // Dirección Ethereum
    public ActorRole Role { get; set; }
    public ActorStatus Status { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Ubicacion { get; set; } = string.Empty;
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
}
