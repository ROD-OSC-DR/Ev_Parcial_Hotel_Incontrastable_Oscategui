using System.ComponentModel.DataAnnotations;

namespace HotelIncontrastable.Api.Models;

/// <summary>Datos necesarios para registrar o actualizar una solicitud de reserva.</summary>
public sealed record ReservaRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string NombreContacto { get; init; } = "";

    [Required, EmailAddress, StringLength(120)]
    public string Correo { get; init; } = "";

    [Required, MinLength(1), MaxLength(24)]
    public int[] ProductosIds { get; init; } = [];

    public DateOnly FechaEntrada { get; init; }

    public DateOnly FechaSalida { get; init; }

    [Range(1, 30)]
    public int Huespedes { get; init; }
}
