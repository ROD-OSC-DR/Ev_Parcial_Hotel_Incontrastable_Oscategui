namespace HotelIncontrastable.Api.Models;

public sealed record DetalleReserva(
    int ProductoId,
    string Nombre,
    decimal PrecioListaPorNoche,
    int DescuentoAplicado,
    decimal PrecioAplicadoPorNoche);
