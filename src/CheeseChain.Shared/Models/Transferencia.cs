using CheeseChain.Shared.Enums;

namespace CheeseChain.Shared.Models;

public class Transferencia
{
    public int            Id             { get; set; }
    public string         FromAddress    { get; set; } = string.Empty;
    public string         ToAddress      { get; set; } = string.Empty;
    public int            LoteId         { get; set; }
    public DateTime       FechaSolicitud { get; set; }
    public TransferStatus Status         { get; set; }

    // ── Campos enriquecidos (JOIN con actores) ────────────────────────────────
    /// <summary>Nombre del actor que envía (null si no está registrado en la BD).</summary>
    public string? FromNombre { get; set; }
    /// <summary>Rol del actor que envía: Fabricante, HubLogistico, ComercioDetallista…</summary>
    public string? FromRol    { get; set; }
    /// <summary>Nombre del actor receptor.</summary>
    public string? ToNombre   { get; set; }
    /// <summary>Rol del actor receptor.</summary>
    public string? ToRol      { get; set; }
}
