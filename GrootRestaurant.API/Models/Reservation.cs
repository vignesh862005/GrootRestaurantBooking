
using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.Models
{
    public class Reservation
    {
        public int ReservationId { get; set; }

        [Range(1, int.MaxValue)]
        public int CustomerId { get; set; }

        [Range(1, int.MaxValue)]
        public int TableId { get; set; }

        public DateTime ReservationDateTime { get; set; }

        [Range(1, 30)]
        public int NumberOfGuests { get; set; }

        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Customer? Customer { get; set; }

        public RestaurantTable? RestaurantTable { get; set; }
    }
}
