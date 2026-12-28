namespace GrootRestaurant.API.DTOs.Reservations;

public sealed record ReservationResponseDto(
    int ReservationId,
    int CustomerId,
    string? CustomerName,
    int TableId,
    string? TableNumber,
    DateTime ReservationDateTime,
    int NumberOfGuests,
    string Status,
    DateTime CreatedAt);
