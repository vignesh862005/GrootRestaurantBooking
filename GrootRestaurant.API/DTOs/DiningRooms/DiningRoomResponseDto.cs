using GrootRestaurant.API.DTOs.RestaurantTables;

namespace GrootRestaurant.API.DTOs.DiningRooms;

public sealed record DiningRoomResponseDto(
    int DiningRoomId,
    string RoomName,
    int Capacity,
    string Description,
    bool IsActive,
    IReadOnlyList<RestaurantTableResponseDto> Tables);
