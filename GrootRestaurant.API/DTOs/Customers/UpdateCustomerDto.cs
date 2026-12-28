using System.ComponentModel.DataAnnotations;

namespace GrootRestaurant.API.DTOs.Customers;

public sealed class UpdateCustomerDto
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;
}
