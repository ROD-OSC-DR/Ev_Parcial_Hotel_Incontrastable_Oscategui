using Microsoft.AspNetCore.Mvc;
using HotelIncontrastable.Api.Services;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/salud")]
public sealed class SaludController(IHotelCatalog catalogo) : ControllerBase
{
    /// <summary>Comprueba la conexión de la API con Supabase PostgreSQL.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        await catalogo.VerificarConexionAsync(cancellationToken);
        return Ok(new
        {
            estado = "disponible",
            servicio = "Hotel Incontrastable API",
            almacenamiento = "Supabase PostgreSQL"
        });
    }
}
