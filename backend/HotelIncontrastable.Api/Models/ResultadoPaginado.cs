namespace HotelIncontrastable.Api.Models;

/// <summary>Resultado paginado de una consulta del catálogo.</summary>
public sealed record ResultadoPaginado<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Pagina,
    int TamanoPagina,
    int TotalPaginas);
