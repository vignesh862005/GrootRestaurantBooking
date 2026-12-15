using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;

namespace GrootRestaurant.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<DiningRoom> DiningRooms { get; set; }
        public DbSet<RestaurantTable> RestaurantTables { get; set; }
    }
}