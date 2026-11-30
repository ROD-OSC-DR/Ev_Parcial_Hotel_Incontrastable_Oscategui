using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/servicios")]
public sealed class ServiciosController(IHotelCatalog catalogo) : ControllerBase
{
    /// <summary>Lista los servicios del hotel.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ServicioHotel>), StatusCodes.Status200OK)]
    public IActionResult Listar() => Ok(catalogo.ObtenerServicios());
}
