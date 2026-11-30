using HotelIncontrastable.Api.Models;
using HotelIncontrastable.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelIncontrastable.Api.Controllers;

[ApiController]
[Route("api/categorias")]
public sealed class CategoriasController(IHotelCatalog catalogo) : ControllerBase
{
    /// <summary>Lista las categorías disponibles.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Categoria>), StatusCodes.Status200OK)]
    public IActionResult Listar() => Ok(catalogo.ObtenerCategorias());

    /// <summary>Obtiene una categoría por identificador.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Categoria), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Obtener(int id)
    {
        var categoria = catalogo.ObtenerCategorias().FirstOrDefault(item => item.Id == id);
        return categoria is null
            ? NotFound(new { error = $"No se encontró la categoría con identificador {id}." })
            : Ok(categoria);
    }
}
