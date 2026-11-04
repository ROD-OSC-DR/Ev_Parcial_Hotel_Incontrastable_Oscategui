using HotelIncontrastable.Api.Models;

namespace HotelIncontrastable.Api.Services;

public interface IHotelCatalog
{
    Task InicializarAsync();

    Task VerificarConexionAsync();

    IReadOnlyList<Categoria> ObtenerCategorias();

    IReadOnlyList<ServicioHotel> ObtenerServicios();

    IReadOnlyList<Promocion> ObtenerPromociones(int? productoId = null);

    Task<Producto?> ObtenerProductoAsync(int id);

    Task<Producto> CrearProductoAsync(Producto producto);

    Task<Producto?> ActualizarProductoAsync(int id, Producto producto);

    Task<(bool Eliminada, bool TieneReservas)> EliminarProductoAsync(int id);

    Task<ResultadoPaginado<Producto>> BuscarProductosAsync(
        string? q,
        int? categoriaId,
        int? huespedes,
        decimal? precioMin,
        decimal? precioMax,
        string? orden,
        int pagina,
        int tamanoPagina);

    Task<IReadOnlyList<Reserva>> ObtenerReservasAsync();

    Task<Reserva?> ObtenerReservaAsync(int id);

    Task<(Reserva? Reserva, string? Error)> CrearReservaAsync(ReservaRequest solicitud);

    Task<(Reserva? Reserva, string? Error)> ActualizarReservaAsync(int id, ReservaRequest solicitud);

    Task<bool> EliminarReservaAsync(int id);
}
