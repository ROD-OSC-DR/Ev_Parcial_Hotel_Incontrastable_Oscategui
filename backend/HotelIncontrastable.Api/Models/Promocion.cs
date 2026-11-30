namespace HotelIncontrastable.Api.Models;

/// <summary>Promoción demostrativa asociada a habitaciones.</summary>
public sealed record Promocion(
    int Id,
    string Nombre,
    string Descripcion,
    string Codigo,
    int PorcentajeDescuento,
    IReadOnlyList<int> ProductosIds,
    bool Activa);
