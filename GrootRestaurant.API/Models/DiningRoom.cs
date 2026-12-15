
using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.Models
{
    public class DiningRoom
    {
        public int DiningRoomId { get; set; }

        [Required]
        [StringLength(100)]
        public string RoomName { get; set; } = string.Empty;

        [Range(1, 200)]
        public int Capacity { get; set; }

        [StringLength(200)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        // One dining room can contain many tables
        public List<RestaurantTable> Tables { get; set; } = new();
    }
}
