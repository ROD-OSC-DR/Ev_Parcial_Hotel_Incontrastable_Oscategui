namespace HotelIncontrastable.Api.Models;

/// <summary>Detalle de precio de una habitación guardado en una solicitud.</summary>
public sealed record DetalleReserva(
    int ProductoId,
    string Nombre,
    decimal PrecioListaPorNoche,
    int DescuentoAplicado,
    decimal PrecioAplicadoPorNoche);
