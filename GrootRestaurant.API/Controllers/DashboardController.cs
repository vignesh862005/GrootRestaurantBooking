
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Data;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Dashboard/customers-count
        [HttpGet("customers-count")]
        public async Task<IActionResult> GetCustomersCount()
        {
            int count = await _context.Customers.CountAsync();

            return Ok(new
            {
                TotalCustomers = count
            });
        }

        // GET: api/Dashboard/todays-reservations
        [HttpGet("todays-reservations")]
        public async Task<IActionResult> GetTodaysReservations()
        {
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);

            int count = await _context.Reservations.CountAsync(
                reservation => reservation.ReservationDateTime >= today &&
                    reservation.ReservationDateTime < tomorrow);

            return Ok(new { TodaysReservations = count });
        }

        // GET: api/Dashboard/diningrooms-count
        [HttpGet("diningrooms-count")]
        public async Task<IActionResult> GetDiningRoomsCount()
        {
            int count = await _context.DiningRooms.CountAsync();

            return Ok(new
            {
                TotalDiningRooms = count
            });
        }

        // GET: api/Dashboard/tables-count
        [HttpGet("tables-count")]
        public async Task<IActionResult> GetTablesCount()
        {
            int count = await _context.RestaurantTables.CountAsync();

            return Ok(new
            {
                TotalTables = count
            });
        }

        // GET: api/Dashboard/active-tables
        [HttpGet("active-tables")]
        public async Task<IActionResult> GetActiveTables()
        {
            int count = await _context.RestaurantTables
                .CountAsync(t => t.IsActive);

            return Ok(new
            {
                ActiveTables = count
            });
        }

        // GET: api/Dashboard/reservations-count
        [HttpGet("reservations-count")]
        public async Task<IActionResult> GetReservationsCount()
        {
            int count = await _context.Reservations.CountAsync();

            return Ok(new
            {
                TotalReservations = count
            });
        }

        // GET: api/Dashboard/pending-reservations
        [HttpGet("pending-reservations")]
        public async Task<IActionResult> GetPendingReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Pending");

            return Ok(new
            {
                PendingReservations = count
            });
        }

        // GET: api/Dashboard/confirmed-reservations
        [HttpGet("confirmed-reservations")]
        public async Task<IActionResult> GetConfirmedReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Confirmed");

            return Ok(new
            {
                ConfirmedReservations = count
            });
        }

        // GET: api/Dashboard/cancelled-reservations
        [HttpGet("cancelled-reservations")]
        public async Task<IActionResult> GetCancelledReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Cancelled");

            return Ok(new
            {
                CancelledReservations = count
            });
        }

        // GET: api/Dashboard/completed-reservations
        [HttpGet("completed-reservations")]
        public async Task<IActionResult> GetCompletedReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Completed");

            return Ok(new
            {
                CompletedReservations = count
            });
        }

        // GET: api/Dashboard/summary
        [HttpGet("summary")]
        public async Task<IActionResult> GetDashboardSummary()
        {
            var summary = new
            {
                TotalCustomers = await _context.Customers.CountAsync(),
                TotalDiningRooms = await _context.DiningRooms.CountAsync(),
                TotalTables = await _context.RestaurantTables.CountAsync(),
                ActiveTables = await _context.RestaurantTables
                    .CountAsync(t => t.IsActive),
                TotalReservations = await _context.Reservations.CountAsync(),
                PendingReservations = await _context.Reservations
                    .CountAsync(r => r.Status == "Pending"),
                ConfirmedReservations = await _context.Reservations
                    .CountAsync(r => r.Status == "Confirmed"),
                CancelledReservations = await _context.Reservations
                    .CountAsync(r => r.Status == "Cancelled"),
                TodaysReservations = await _context.Reservations.CountAsync(
                    reservation => reservation.ReservationDateTime >= DateTime.UtcNow.Date &&
                        reservation.ReservationDateTime < DateTime.UtcNow.Date.AddDays(1)),
                CompletedReservations = await _context.Reservations
                    .CountAsync(r => r.Status == "Completed")
            };

            return Ok(summary);
        }
    }
}
