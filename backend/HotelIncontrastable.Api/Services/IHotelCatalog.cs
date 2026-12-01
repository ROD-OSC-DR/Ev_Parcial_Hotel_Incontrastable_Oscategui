using HotelIncontrastable.Api.Models;

namespace HotelIncontrastable.Api.Services;

public interface IHotelCatalog
{
    Task InicializarAsync();

    Task VerificarConexionAsync(CancellationToken cancellationToken = default);

    IReadOnlyList<Categoria> ObtenerCategorias();

    IReadOnlyList<ServicioHotel> ObtenerServicios();

    IReadOnlyList<Promocion> ObtenerPromociones(int? productoId = null);

    Task<Producto?> ObtenerProductoAsync(int id, CancellationToken cancellationToken = default);

    Task<Producto> CrearProductoAsync(Producto producto, CancellationToken cancellationToken = default);

    Task<Producto?> ActualizarProductoAsync(
        int id,
        Producto producto,
        CancellationToken cancellationToken = default);

    Task<(bool Eliminada, bool TieneReservas)> EliminarProductoAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ResultadoPaginado<Producto>> BuscarProductosAsync(
        string? q,
        int? categoriaId,
        int? huespedes,
        decimal? precioMin,
        decimal? precioMax,
        string? orden,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reserva>> ObtenerReservasAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reserva>> ObtenerReservasPropiasAsync(
        Guid authUserId,
        CancellationToken cancellationToken = default);

    Task<Reserva?> ObtenerReservaAsync(int id, CancellationToken cancellationToken = default);

    Task<Reserva?> ObtenerReservaPropiaAsync(
        int id,
        Guid authUserId,
        CancellationToken cancellationToken = default);

    Task<(Reserva? Reserva, string? Error)> CrearReservaAsync(
        ReservaRequest solicitud,
        Guid authUserId,
        CancellationToken cancellationToken = default);

    Task<(Reserva? Reserva, string? Error)> ActualizarReservaAsync(
        int id,
        ReservaRequest solicitud,
        CancellationToken cancellationToken = default);

    Task<bool> EliminarReservaAsync(int id, CancellationToken cancellationToken = default);
}
