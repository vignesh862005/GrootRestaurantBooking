namespace GrootRestaurant.API.DTOs.Customers;

public sealed record CustomerResponseDto(
    int CustomerId,
    string FullName,
    string Email,
    string PhoneNumber,
    DateTime CreatedAt);
