namespace CheeseChain.Shared.DTOs;

/// <summary>DTO para actualizar el hash IPFS/Pinata de un lote existente.</summary>
public class ActualizarIpfsDto
{
    /// <summary>Nuevo CID de IPFS (Pinata). Vacío para eliminar la imagen.</summary>
    public string? IpfsMetadataHash { get; set; }
}
