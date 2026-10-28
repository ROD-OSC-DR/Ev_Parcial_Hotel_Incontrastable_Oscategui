using HotelIncontrastable.Api.Models;

namespace HotelIncontrastable.Api.Services;

public interface IHotelCatalog
{
    IReadOnlyList<Categoria> ObtenerCategorias();

    IReadOnlyList<ServicioHotel> ObtenerServicios();

    IReadOnlyList<Promocion> ObtenerPromociones(int? productoId = null);

    Producto? ObtenerProducto(int id);

    Producto CrearProducto(Producto producto);

    Producto? ActualizarProducto(int id, Producto producto);

    bool EliminarProducto(int id, out bool tieneReservas);

    ResultadoPaginado<Producto> BuscarProductos(
        string? q,
        int? categoriaId,
        int? huespedes,
        decimal? precioMin,
        decimal? precioMax,
        string? orden,
        int pagina,
        int tamanoPagina);

    IReadOnlyList<Reserva> ObtenerReservas();

    Reserva? ObtenerReserva(int id);

    Reserva? CrearReserva(ReservaRequest solicitud, out string? error);

    Reserva? ActualizarReserva(int id, ReservaRequest solicitud, out string? error);

    bool EliminarReserva(int id);
}
