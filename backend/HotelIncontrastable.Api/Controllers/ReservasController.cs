using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/reservas")]
public sealed class ReservasController(IHotelCatalog catalogo) : ControllerBase
{
    [HttpGet]
    public IActionResult Listar() => Ok(catalogo.ObtenerReservas());

    [HttpGet("{id:int}")]
    public IActionResult Obtener(int id)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var reserva = catalogo.ObtenerReserva(id);
        return reserva is null
            ? NotFound(new { error = $"No se encontró la reserva con identificador {id}." })
            : Ok(reserva);
    }

    [HttpPost]
    public IActionResult Crear([FromBody] ReservaRequest solicitud)
    {
        var reserva = catalogo.CrearReserva(solicitud, out var error);
        return reserva is null
            ? BadRequest(new { error })
            : CreatedAtAction(nameof(Obtener), new { id = reserva.Id }, reserva);
    }

    [HttpPut("{id:int}")]
    public IActionResult Actualizar(int id, [FromBody] ReservaRequest solicitud)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var reserva = catalogo.ActualizarReserva(id, solicitud, out var error);
        if (reserva is not null)
        {
            return Ok(reserva);
        }

        return error is null
            ? NotFound(new { error = $"No se encontró la reserva con identificador {id}." })
            : BadRequest(new { error });
    }

    [HttpDelete("{id:int}")]
    public IActionResult Eliminar(int id)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        return catalogo.EliminarReserva(id)
            ? NoContent()
            : NotFound(new { error = $"No se encontró la reserva con identificador {id}." });
    }
}
