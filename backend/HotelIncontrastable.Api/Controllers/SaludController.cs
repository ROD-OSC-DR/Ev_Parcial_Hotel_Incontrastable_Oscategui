using Microsoft.AspNetCore.Mvc;
using HotelIncontrastable.Api.Services;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/salud")]
public sealed class SaludController(IHotelCatalog catalogo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obtener()
    {
        await catalogo.VerificarConexionAsync();
        return Ok(new
        {
            estado = "disponible",
            servicio = "Hotel Incontrastable API",
            almacenamiento = "Cloud Firestore"
        });
    }
}
