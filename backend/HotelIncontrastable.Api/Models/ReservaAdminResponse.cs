namespace HotelIncontrastable.Api.Models;

/// <summary>Reserva devuelta por las operaciones administrativas de la API.</summary>
public sealed record ReservaAdminResponse(
    int Id,
    string Codigo,
    string NombreContacto,
    string Correo,
    IReadOnlyList<int> ProductosIds,
    DateOnly FechaEntrada,
    DateOnly FechaSalida,
    int Huespedes,
    decimal TotalEstimado,
    DateTimeOffset CreadaUtc,
    IReadOnlyList<DetalleReserva> DetalleProductos);
