using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/promociones")]
public sealed class PromocionesController(IHotelCatalog catalogo) : ControllerBase
{
    /// <summary>Lista promociones, opcionalmente filtradas por habitación.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Promocion>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Listar(
        [FromQuery] int? productoId,
        CancellationToken cancellationToken)
    {
        if (productoId is < 1)
        {
            return BadRequest(new { error = "El identificador del producto debe ser positivo." });
        }

        if (productoId is not null &&
            await catalogo.ObtenerProductoAsync(productoId.Value, cancellationToken) is null)
        {
            return NotFound(new { error = $"No se encontró la habitación con identificador {productoId}." });
        }

        return Ok(catalogo.ObtenerPromociones(productoId));
    }
}
