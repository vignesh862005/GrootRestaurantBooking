using Microsoft.AspNetCore.Identity;

namespace GrootRestaurant.API.Auth;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}