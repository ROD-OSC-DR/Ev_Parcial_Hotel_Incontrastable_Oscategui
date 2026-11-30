using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/productos")]
public sealed class ProductosController(IHotelCatalog catalogo) : ControllerBase
{
    /// <summary>Busca habitaciones del catálogo con filtros y paginación.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ResultadoPaginado<Producto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? q,
        [FromQuery] int? categoriaId,
        [FromQuery] int? huespedes,
        [FromQuery] decimal? precioMin,
        [FromQuery] decimal? precioMax,
        [FromQuery] string? orden,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 8,
        CancellationToken cancellationToken = default)
    {
        if (categoriaId is < 1 ||
            (categoriaId is not null && !catalogo.ObtenerCategorias().Any(categoria => categoria.Id == categoriaId)) ||
            huespedes is < 1 ||
            precioMin is < 0 ||
            precioMax is < 0 ||
            (precioMin is not null && precioMax is not null && precioMin > precioMax) ||
            pagina < 1 ||
            tamanoPagina is < 1 or > 24 ||
            (orden is not null && orden is not ("precio-asc" or "precio-desc" or "capacidad-desc")))
        {
            return BadRequest(new
            {
                error = "Parámetros de búsqueda inválidos.",
                detalle = "Revisa categoría, capacidad, rango de precio, orden, página y tamaño de página."
            });
        }

        return Ok(await catalogo.BuscarProductosAsync(
            q,
            categoriaId,
            huespedes,
            precioMin,
            precioMax,
            orden,
            pagina,
            tamanoPagina,
            cancellationToken));
    }

    /// <summary>Obtiene una habitación por identificador.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Producto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(int id, CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var producto = await catalogo.ObtenerProductoAsync(id, cancellationToken);
        return producto is null
            ? NotFound(new { error = $"No se encontró la habitación con identificador {id}." })
            : Ok(producto);
    }

    /// <summary>Crea una habitación. Requiere un usuario autenticado con rol admin.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    [ProducesResponseType(typeof(HabitacionAdminResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Crear(
        [FromBody] HabitacionRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (!ImagenPermitida(solicitud.ImagenUrl))
        {
            return BadRequest(new { error = "La imagen debe ser una URL HTTPS de images.unsplash.com." });
        }

        var producto = await catalogo.CrearProductoAsync(ComoProducto(solicitud), cancellationToken);
        var response = ComoRespuesta(producto);
        return CreatedAtAction(nameof(Obtener), new { id = producto.Id }, response);
    }

    /// <summary>Actualiza una habitación. Requiere un usuario autenticado con rol admin.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(HabitacionAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(
        int id,
        [FromBody] HabitacionRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        if (!ImagenPermitida(solicitud.ImagenUrl))
        {
            return BadRequest(new { error = "La imagen debe ser una URL HTTPS de images.unsplash.com." });
        }

        var producto = await catalogo.ActualizarProductoAsync(id, ComoProducto(solicitud), cancellationToken);
        return producto is null
            ? NotFound(new { error = $"No se encontró la habitación con identificador {id}." })
            : Ok(ComoRespuesta(producto));
    }

    /// <summary>Elimina una habitación que no esté asociada a solicitudes activas.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var resultado = await catalogo.EliminarProductoAsync(id, cancellationToken);
        if (resultado.Eliminada)
        {
            return NoContent();
        }

        return resultado.TieneReservas
            ? Conflict(new { error = "No se puede eliminar una habitación asociada a solicitudes de reserva." })
            : NotFound(new { error = $"No se encontró la habitación con identificador {id}." });
    }

    private static Producto ComoProducto(HabitacionRequest solicitud) => new(
        0,
        solicitud.Nombre.Trim(),
        solicitud.Descripcion.Trim(),
        solicitud.PrecioPorNoche,
        solicitud.Capacidad,
        solicitud.MetrosCuadrados,
        solicitud.TipoCama.Trim(),
        solicitud.CategoriaId,
        solicitud.Caracteristicas.Select(caracteristica => caracteristica.Trim()).ToArray(),
        solicitud.ImagenUrl.Trim(),
        solicitud.Destacado);

    private static HabitacionAdminResponse ComoRespuesta(Producto producto) => new(
        producto.Id,
        producto.Nombre,
        producto.Descripcion,
        producto.PrecioPorNoche,
        producto.Capacidad,
        producto.MetrosCuadrados,
        producto.TipoCama,
        producto.CategoriaId,
        producto.Caracteristicas,
        producto.ImagenUrl,
        producto.Destacado);

    private static bool ImagenPermitida(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        string.Equals(uri.Host, "images.unsplash.com", StringComparison.OrdinalIgnoreCase);
}
