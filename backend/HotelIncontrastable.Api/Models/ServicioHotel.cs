namespace HotelIncontrastable.Api.Models;

/// <summary>Servicio informativo ofrecido por el hotel.</summary>
public sealed record ServicioHotel(
    int Id,
    string Nombre,
    string Descripcion,
    string Icono,
    bool Incluido);
