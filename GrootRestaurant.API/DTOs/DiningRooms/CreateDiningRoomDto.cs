using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.DTOs.DiningRooms;

public sealed class CreateDiningRoomDto
{
    [Required, StringLength(100)]
    public string RoomName { get; set; } = string.Empty;

    [Range(1, 200)]
    public int Capacity { get; set; }

    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
