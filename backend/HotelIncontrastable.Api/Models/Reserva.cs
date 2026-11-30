namespace HotelIncontrastable.Api.Models;

/// <summary>Solicitud de estadía registrada por un usuario.</summary>
public sealed record Reserva(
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
