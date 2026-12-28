
using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.Models
{
    public class Customer
    {
        public int CustomerId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public string? IdentityUserId { get; set; }
        public ICollection<Reservation> Reservations { get; set; }
    = new List<Reservation>();
    }
}
