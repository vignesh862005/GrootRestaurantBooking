using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Auth;

namespace GrootRestaurant.API.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Reservation>()
                .HasOne(reservation => reservation.Customer)
                .WithMany(customer => customer.Reservations)
                .HasForeignKey(reservation => reservation.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>()
                .HasOne(reservation => reservation.RestaurantTable)
                .WithMany()
                .HasForeignKey(reservation => reservation.TableId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RestaurantTable>()
                .HasOne(table => table.DiningRoom)
                .WithMany(room => room.Tables)
                .HasForeignKey(table => table.DiningRoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>()
                .Property(reservation => reservation.Status)
                .HasMaxLength(30)
                .IsRequired();
        }
    }
}