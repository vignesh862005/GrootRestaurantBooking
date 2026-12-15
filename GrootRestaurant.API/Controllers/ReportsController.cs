
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Data;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Reports/total
        [HttpGet("total")]
        public async Task<IActionResult> GetTotalReservations()
        {
            int total = await _context.Reservations.CountAsync();
            return Ok(new { TotalReservations = total });
        }

        // GET: api/Reports/pending
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Pending");

            return Ok(new { PendingReservations = count });
        }

        // GET: api/Reports/confirmed
        [HttpGet("confirmed")]
        public async Task<IActionResult> GetConfirmedReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Confirmed");

            return Ok(new { ConfirmedReservations = count });
        }

        // GET: api/Reports/cancelled
        [HttpGet("cancelled")]
        public async Task<IActionResult> GetCancelledReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Cancelled");

            return Ok(new { CancelledReservations = count });
        }

        // GET: api/Reports/completed
        [HttpGet("completed")]
        public async Task<IActionResult> GetCompletedReservations()
        {
            int count = await _context.Reservations
                .CountAsync(r => r.Status == "Completed");

            return Ok(new { CompletedReservations = count });
        }

        // GET: api/Reports/today
        [HttpGet("today")]
        public async Task<IActionResult> GetTodayReservations()
        {
            var today = DateTime.UtcNow.Date;

            var reservations = await _context.Reservations
                .Where(r => r.ReservationDateTime.Date == today)
                .ToListAsync();

            return Ok(reservations);
        }

        // GET: api/Reports/monthly
        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlyReservations(
            int year, int month)
        {
            if (month < 1 || month > 12)
                return BadRequest("Invalid month.");

            var reservations = await _context.Reservations
                .Where(r =>
                    r.ReservationDateTime.Year == year &&
                    r.ReservationDateTime.Month == month)
                .ToListAsync();

            return Ok(reservations);
        }

        // GET: api/Reports/customers
        [HttpGet("customers")]
        public async Task<IActionResult> GetTotalCustomers()
        {
            int total = await _context.Customers.CountAsync();

            return Ok(new { TotalCustomers = total });
        }

        // GET: api/Reports/dashboard
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var report = new
            {
                TotalReservations =
                    await _context.Reservations.CountAsync(),

                Pending =
                    await _context.Reservations.CountAsync(
                        r => r.Status == "Pending"),

                Confirmed =
                    await _context.Reservations.CountAsync(
                        r => r.Status == "Confirmed"),

                Cancelled =
                    await _context.Reservations.CountAsync(
                        r => r.Status == "Cancelled"),

                Completed =
                    await _context.Reservations.CountAsync(
                        r => r.Status == "Completed"),

                TotalCustomers =
                    await _context.Customers.CountAsync()
            };

            return Ok(report);
        }
    }
}
