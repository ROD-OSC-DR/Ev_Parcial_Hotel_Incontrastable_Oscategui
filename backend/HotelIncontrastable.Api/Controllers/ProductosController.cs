using HotelIncontrastable.Api.Services;
using HotelIncontrastable.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/productos")]
public sealed class ProductosController(IHotelCatalog catalogo) : ControllerBase
{
    [HttpGet]
    public IActionResult Listar(
        [FromQuery] string? q,
        [FromQuery] int? categoriaId,
        [FromQuery] int? huespedes,
        [FromQuery] decimal? precioMin,
        [FromQuery] decimal? precioMax,
        [FromQuery] string? orden,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 8)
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

        return Ok(catalogo.BuscarProductos(q, categoriaId, huespedes, precioMin, precioMax, orden, pagina, tamanoPagina));
    }

    [HttpGet("{id:int}")]
    public IActionResult Obtener(int id)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var producto = catalogo.ObtenerProducto(id);
        return producto is null
            ? NotFound(new { error = $"No se encontró la habitación con identificador {id}." })
            : Ok(producto);
    }

    [HttpPost]
    public IActionResult Crear([FromBody] HabitacionRequest solicitud)
    {
        if (!catalogo.ObtenerCategorias().Any(categoria => categoria.Id == solicitud.CategoriaId))
        {
            return BadRequest(new { error = "La categoría seleccionada no existe." });
        }

        if (solicitud.Caracteristicas.Any(string.IsNullOrWhiteSpace))
        {
            return BadRequest(new { error = "Las características no pueden estar vacías." });
        }

        var producto = catalogo.CrearProducto(CrearProducto(solicitud));
        return CreatedAtAction(nameof(Obtener), new { id = producto.Id }, producto);
    }

    [HttpPut("{id:int}")]
    public IActionResult Actualizar(int id, [FromBody] HabitacionRequest solicitud)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        if (!catalogo.ObtenerCategorias().Any(categoria => categoria.Id == solicitud.CategoriaId))
        {
            return BadRequest(new { error = "La categoría seleccionada no existe." });
        }

        if (solicitud.Caracteristicas.Any(string.IsNullOrWhiteSpace))
        {
            return BadRequest(new { error = "Las características no pueden estar vacías." });
        }

        var producto = catalogo.ActualizarProducto(id, CrearProducto(solicitud));
        return producto is null
            ? NotFound(new { error = $"No se encontró la habitación con identificador {id}." })
            : Ok(producto);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Eliminar(int id)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        if (!catalogo.EliminarProducto(id, out var tieneReservas))
        {
            if (tieneReservas)
            {
                return Conflict(new { error = "No se puede eliminar la habitación porque está asociada a una o más reservas." });
            }

            return NotFound(new { error = $"No se encontró la habitación con identificador {id}." });
        }

        return NoContent();
    }

    private static Producto CrearProducto(HabitacionRequest solicitud) => new(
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
}
