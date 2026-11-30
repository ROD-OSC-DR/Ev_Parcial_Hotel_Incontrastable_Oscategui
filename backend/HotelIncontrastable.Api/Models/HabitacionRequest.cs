using System.ComponentModel.DataAnnotations;

namespace HotelIncontrastable.Api.Models;

/// <summary>Datos necesarios para crear o actualizar una habitación.</summary>
public sealed record HabitacionRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Nombre { get; init; } = "";

    [Required, StringLength(1000, MinimumLength = 5)]
    public string Descripcion { get; init; } = "";

    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true)]
    public decimal PrecioPorNoche { get; init; }

    [Range(1, 30)]
    public int Capacidad { get; init; }

    [Range(1, 1000)]
    public int MetrosCuadrados { get; init; }

    [Required, StringLength(120, MinimumLength = 2)]
    public string TipoCama { get; init; } = "";

    [Range(1, 4)]
    public int CategoriaId { get; init; }

    [Required, MinLength(1), MaxLength(12)]
    public List<string> Caracteristicas { get; init; } = [];

    [Required, StringLength(500)]
    public string ImagenUrl { get; init; } = "";

    public bool Destacado { get; init; }
}
