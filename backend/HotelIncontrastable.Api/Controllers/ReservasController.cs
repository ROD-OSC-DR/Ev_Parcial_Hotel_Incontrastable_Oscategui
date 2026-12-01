using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/reservas")]
public sealed class ReservasController(IHotelCatalog catalogo) : ControllerBase
{
    /// <summary>Lista las solicitudes. Requiere un usuario autenticado con rol admin.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType(typeof(IReadOnlyList<ReservaAdminResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var reservas = await catalogo.ObtenerReservasAsync(cancellationToken);
        return Ok(reservas.Select(ComoRespuesta).ToArray());
    }

    /// <summary>Lista únicamente las solicitudes vinculadas a la cuenta autenticada.</summary>
    [Authorize]
    [HttpGet("propias")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(IReadOnlyList<ReservaClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListarPropias(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthorized(new { error = "La sesión no contiene una identidad de usuario válida." });
        }

        var reservas = await catalogo.ObtenerReservasPropiasAsync(userId, cancellationToken);
        return Ok(reservas.Select(ComoRespuestaCliente).ToArray());
    }

    /// <summary>Obtiene una solicitud por identificador. Requiere rol admin.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ReservaAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(int id, CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var reserva = await catalogo.ObtenerReservaAsync(id, cancellationToken);
        return reserva is null
            ? NotFound(new { error = $"No se encontró la solicitud con identificador {id}." })
            : Ok(ComoRespuesta(reserva));
    }

    /// <summary>Obtiene una solicitud del usuario autenticado, sin exponer reservas ajenas.</summary>
    [Authorize]
    [HttpGet("propias/{id:int}")]
    [ProducesResponseType(typeof(ReservaAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPropia(int id, CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthorized(new { error = "La sesión no contiene una identidad de usuario válida." });
        }

        var reserva = await catalogo.ObtenerReservaPropiaAsync(id, userId, cancellationToken);
        return reserva is null
            ? NotFound(new { error = $"No se encontró la solicitud propia con identificador {id}." })
            : Ok(ComoRespuesta(reserva));
    }

    /// <summary>Registra una solicitud para el usuario autenticado.</summary>
    [Authorize]
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ReservaAdminResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Crear(
        [FromBody] ReservaRequest solicitud,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirst("sub")?.Value;
        var email = User.FindFirst("email")?.Value;
        if (!Guid.TryParse(userIdValue, out var userId) || string.IsNullOrWhiteSpace(email))
        {
            return Unauthorized(new { error = "La sesión no contiene una identidad de usuario válida." });
        }

        var solicitudAutenticada = solicitud with { Correo = email };
        var (reserva, error) = await catalogo.CrearReservaAsync(solicitudAutenticada, userId, cancellationToken);
        if (reserva is null)
        {
            return BadRequest(new { error });
        }

        return CreatedAtAction(nameof(ObtenerPropia), new { id = reserva.Id }, ComoRespuesta(reserva));
    }

    /// <summary>Actualiza una solicitud. Requiere un usuario autenticado con rol admin.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpPut("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ReservaAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(
        int id,
        [FromBody] ReservaRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        var (reserva, error) = await catalogo.ActualizarReservaAsync(id, solicitud, cancellationToken);
        if (error is not null)
        {
            return BadRequest(new { error });
        }

        return reserva is null
            ? NotFound(new { error = $"No se encontró la solicitud con identificador {id}." })
            : Ok(ComoRespuesta(reserva));
    }

    /// <summary>Elimina una solicitud. Requiere un usuario autenticado con rol admin.</summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken cancellationToken)
    {
        if (id < 1)
        {
            return BadRequest(new { error = "El identificador debe ser un entero positivo." });
        }

        return await catalogo.EliminarReservaAsync(id, cancellationToken)
            ? NoContent()
            : NotFound(new { error = $"No se encontró la solicitud con identificador {id}." });
    }

    private static ReservaAdminResponse ComoRespuesta(Reserva reserva) => new(
        reserva.Id,
        reserva.Codigo,
        reserva.NombreContacto,
        reserva.Correo,
        reserva.ProductosIds,
        reserva.FechaEntrada,
        reserva.FechaSalida,
        reserva.Huespedes,
        reserva.TotalEstimado,
        reserva.CreadaUtc,
        reserva.DetalleProductos);

    private static ReservaClienteResponse ComoRespuestaCliente(Reserva reserva) => new(
        reserva.Id,
        reserva.Codigo,
        reserva.DetalleProductos,
        reserva.FechaEntrada,
        reserva.FechaSalida,
        reserva.Huespedes,
        reserva.TotalEstimado,
        reserva.CreadaUtc);
}
