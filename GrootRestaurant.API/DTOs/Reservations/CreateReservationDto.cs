using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.DTOs.Reservations;

public sealed class CreateReservationDto
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Range(1, int.MaxValue)]
    public int TableId { get; set; }

    public DateTime ReservationDateTime { get; set; }

    [Range(1, 30)]
    public int NumberOfGuests { get; set; }
}
