namespace GrootRestaurant.API.DTOs.RestaurantTables;

public sealed record RestaurantTableResponseDto(
    int TableId,
    string TableNumber,
    int Capacity,
    string Location,
    bool IsActive,
    int DiningRoomId);
