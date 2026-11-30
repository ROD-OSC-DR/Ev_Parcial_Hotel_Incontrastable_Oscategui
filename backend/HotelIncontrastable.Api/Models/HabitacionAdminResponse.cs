namespace HotelIncontrastable.Api.Models;

/// <summary>Habitación devuelta por las operaciones administrativas de la API.</summary>
public sealed record HabitacionAdminResponse(
    int Id,
    string Nombre,
    string Descripcion,
    decimal PrecioPorNoche,
    int Capacidad,
    int MetrosCuadrados,
    string TipoCama,
    int CategoriaId,
    IReadOnlyList<string> Caracteristicas,
    string ImagenUrl,
    bool Destacado);
