using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.Models
{
    public class RestaurantTable
    {
        [Key]
        public int TableId { get; set; }

        [Required]
        [StringLength(20)]
        public string TableNumber { get; set; } = string.Empty;
       
        [Required]
        [Range(1, 30)]
        public int Capacity { get; set; }

        [Required]
        [StringLength(50)]
        public string Location { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        [Range(1, int.MaxValue)]
        public int DiningRoomId { get; set; }

        public DiningRoom? DiningRoom { get; set; }
    }
}