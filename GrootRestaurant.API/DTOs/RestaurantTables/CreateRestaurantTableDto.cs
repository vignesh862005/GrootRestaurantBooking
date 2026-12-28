using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.DTOs.RestaurantTables;

public sealed class CreateRestaurantTableDto
{
    [Required, StringLength(20)]
    public string TableNumber { get; set; } = string.Empty;

    [Range(1, 30)]
    public int Capacity { get; set; }

    [Required, StringLength(50)]
    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue)]
    public int DiningRoomId { get; set; }
}
