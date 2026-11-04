using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/reservas")]
public sealed class ReservasController(IHotelCatalog catalogo) : ControllerBase
{
    [HttpGet]
    public IActionResult Listar() => GestionNoDisponible();

    [HttpGet("{id:int}")]
    public IActionResult Obtener(int id) => GestionNoDisponible();

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] ReservaRequest solicitud)
    {
        var (reserva, error) = await catalogo.CrearReservaAsync(solicitud);
        if (reserva is null)
        {
            return BadRequest(new { error });
        }

        return StatusCode(StatusCodes.Status201Created, reserva);
    }

    [HttpPut("{id:int}")]
    public IActionResult Actualizar(int id, [FromBody] ReservaRequest solicitud) => GestionNoDisponible();

    [HttpDelete("{id:int}")]
    public IActionResult Eliminar(int id) => GestionNoDisponible();

    private IActionResult GestionNoDisponible() => StatusCode(StatusCodes.Status403Forbidden, new
    {
        error = "La consulta y gestión de reservas estará disponible cuando se implemente la autenticación de administradores."
    });
}
