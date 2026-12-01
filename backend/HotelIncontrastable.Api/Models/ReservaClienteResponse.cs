namespace HotelIncontrastable.Api.Models;

/// <summary>Resumen de una solicitud de reserva visible para su propietario.</summary>
public sealed record ReservaClienteResponse(
    int Id,
    string Codigo,
    IReadOnlyList<DetalleReserva> DetalleProductos,
    DateOnly FechaEntrada,
    DateOnly FechaSalida,
    int Huespedes,
    decimal TotalEstimado,
    DateTimeOffset CreadaUtc);
