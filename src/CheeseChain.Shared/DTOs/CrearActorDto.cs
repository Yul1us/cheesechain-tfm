using CheeseChain.Shared.Enums;
using System.ComponentModel.DataAnnotations;

namespace CheeseChain.Shared.DTOs;

/// <summary>
/// DTO para el registro de un nuevo actor en el sistema.
/// Usado por el Admin para aprobar Fabricantes, Hubs Logísticos y Comercios.
/// </summary>
public class CrearActorDto
{
    /// <summary>Dirección Ethereum del actor (42 chars, empieza con 0x).</summary>
    [Required(ErrorMessage = "La dirección wallet es obligatoria")]
    [StringLength(42, MinimumLength = 42, ErrorMessage = "Debe ser una dirección Ethereum válida (42 chars)")]
    public string DireccionWallet { get; set; } = string.Empty;

    /// <summary>Nombre del actor (empresa o persona).</summary>
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(200, ErrorMessage = "Máximo 200 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Rol del actor en la cadena de suministro.</summary>
    [Required(ErrorMessage = "El rol es obligatorio")]
    public ActorRole Rol { get; set; }

    /// <summary>Descripción de la ubicación física (ciudad, país).</summary>
    [StringLength(500, ErrorMessage = "Máximo 500 caracteres")]
    public string Ubicacion { get; set; } = string.Empty;

    /// <summary>Latitud GPS (coordenada decimal, ej: 40.416775).</summary>
    [Range(-90.0, 90.0, ErrorMessage = "Latitud fuera de rango [-90, 90]")]
    public double Latitud { get; set; }

    /// <summary>Longitud GPS (coordenada decimal, ej: -3.703790).</summary>
    [Range(-180.0, 180.0, ErrorMessage = "Longitud fuera de rango [-180, 180]")]
    public double Longitud { get; set; }
}
