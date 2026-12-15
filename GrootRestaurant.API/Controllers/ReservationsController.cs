
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReservationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ReservationsController> _logger;

        // Constructor
        public ReservationsController(
            ApplicationDbContext context,
            ILogger<ReservationsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =====================================
        // GET: api/Reservations
        // Get all reservations
        // =====================================
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetReservations()
        {
            _logger.LogInformation("Getting all reservations.");

            var reservations = await _context.Reservations
                .Include(r => r.Customer)
                .Include(r => r.RestaurantTable)
                .ToListAsync();

            _logger.LogInformation(
                "Retrieved {Count} reservations.",
                reservations.Count);

            return Ok(reservations);
        }

        // =====================================
        // GET: api/Reservations/1
        // Get reservation by ID
        // =====================================
        [HttpGet("{id}")]
        public async Task<ActionResult<Reservation>> GetReservation(int id)
        {
            _logger.LogInformation(
                "Getting reservation with ID {ReservationId}.", id);

            var reservation = await _context.Reservations
                .Include(r => r.Customer)
                .Include(r => r.RestaurantTable)
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
            {
                _logger.LogWarning(
                    "Reservation {ReservationId} not found.", id);

                return NotFound("Reservation not found.");
            }

            return Ok(reservation);
        }

        // =====================================
        // GET: api/Reservations/availability
        // Check table availability
        // =====================================
        [HttpGet("availability")]
        public async Task<IActionResult> CheckAvailability(
            int tableId,
            DateTime reservationDateTime)
        {
            _logger.LogInformation(
                "Checking availability for table {TableId}.", tableId);

            var table = await _context.RestaurantTables.FindAsync(tableId);

            if (table == null)
            {
                return NotFound("Restaurant table not found.");
            }

            if (!table.IsActive)
            {
                return BadRequest("Restaurant table is inactive.");
            }

            if (reservationDateTime <= DateTime.UtcNow)
            {
                return BadRequest(
                    "Please select a future reservation time.");
            }

            DateTime startTime = reservationDateTime;
            DateTime endTime = startTime.AddHours(1);

            bool isBooked = await _context.Reservations
                .AnyAsync(r =>
                    r.TableId == tableId &&
                    r.Status != "Cancelled" &&
                    r.ReservationDateTime > startTime.AddHours(-1) &&
                    r.ReservationDateTime < endTime);

            if (isBooked)
            {
                _logger.LogInformation(
                    "Table {TableId} is already booked.", tableId);

                return Ok(new
                {
                    TableId = tableId,
                    Available = false,
                    Message = "Table is already booked."
                });
            }

            return Ok(new
            {
                TableId = tableId,
                Available = true,
                Message = "Table is available."
            });
        }

        // =====================================
        // POST: api/Reservations
        // Create new reservation
        // =====================================
        [HttpPost]
        public async Task<ActionResult<Reservation>> CreateReservation(
            Reservation reservation)
        {
            _logger.LogInformation(
                "Creating reservation for customer {CustomerId}.",
                reservation.CustomerId);

            if (reservation.CustomerId <= 0 ||
                reservation.TableId <= 0 ||
                reservation.NumberOfGuests <= 0 ||
                reservation.ReservationDateTime <= DateTime.UtcNow)
            {
                _logger.LogWarning("Invalid reservation details.");

                return BadRequest("Invalid reservation details.");
            }

            var customer = await _context.Customers
                .FindAsync(reservation.CustomerId);

            if (customer == null)
            {
                return BadRequest("Customer does not exist.");
            }

            var table = await _context.RestaurantTables
                .FindAsync(reservation.TableId);

            if (table == null)
            {
                return BadRequest("Restaurant table does not exist.");
            }

            if (!table.IsActive)
            {
                return BadRequest("Restaurant table is not active.");
            }

            if (reservation.NumberOfGuests > table.Capacity)
            {
                return BadRequest(
                    "Number of guests exceeds table capacity.");
            }

            DateTime newStartTime = reservation.ReservationDateTime;
            DateTime newEndTime = newStartTime.AddHours(1);

            bool isAlreadyBooked = await _context.Reservations
                .AnyAsync(r =>
                    r.TableId == reservation.TableId &&
                    r.Status != "Cancelled" &&
                    r.ReservationDateTime > newStartTime.AddHours(-1) &&
                    r.ReservationDateTime < newEndTime);

            if (isAlreadyBooked)
            {
                return BadRequest(
                    "Restaurant table is already booked during this time.");
            }

            reservation.ReservationId = 0;
            reservation.Status = "Pending";
            reservation.CreatedAt = DateTime.UtcNow;

            _context.Reservations.Add(reservation);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reservation {ReservationId} created successfully.",
                reservation.ReservationId);

            return CreatedAtAction(
                nameof(GetReservation),
                new { id = reservation.ReservationId },
                reservation);
        }

        // =====================================
        // PUT: api/Reservations/1
        // Update reservation
        // =====================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateReservation(
            int id,
            Reservation updatedReservation)
        {
            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
            {
                return NotFound("Reservation not found.");
            }

            if (updatedReservation.CustomerId <= 0 ||
                updatedReservation.TableId <= 0 ||
                updatedReservation.NumberOfGuests <= 0 ||
                updatedReservation.ReservationDateTime <= DateTime.UtcNow)
            {
                return BadRequest("Invalid reservation details.");
            }

            var customer = await _context.Customers
                .FindAsync(updatedReservation.CustomerId);

            if (customer == null)
            {
                return BadRequest("Customer does not exist.");
            }

            var table = await _context.RestaurantTables
                .FindAsync(updatedReservation.TableId);

            if (table == null || !table.IsActive)
            {
                return BadRequest(
                    "Restaurant table does not exist or is inactive.");
            }

            if (updatedReservation.NumberOfGuests > table.Capacity)
            {
                return BadRequest(
                    "Number of guests exceeds table capacity.");
            }

            DateTime newStartTime = updatedReservation.ReservationDateTime;
            DateTime newEndTime = newStartTime.AddHours(1);

            bool isAlreadyBooked = await _context.Reservations
                .AnyAsync(r =>
                    r.ReservationId != id &&
                    r.TableId == updatedReservation.TableId &&
                    r.Status != "Cancelled" &&
                    r.ReservationDateTime > newStartTime.AddHours(-1) &&
                    r.ReservationDateTime < newEndTime);

            if (isAlreadyBooked)
            {
                return BadRequest(
                    "Restaurant table is already booked during this time.");
            }

            reservation.CustomerId = updatedReservation.CustomerId;
            reservation.TableId = updatedReservation.TableId;
            reservation.ReservationDateTime =
                updatedReservation.ReservationDateTime;
            reservation.NumberOfGuests =
                updatedReservation.NumberOfGuests;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reservation {ReservationId} updated successfully.",
                reservation.ReservationId);

            return Ok(new
            {
                Message = "Reservation updated successfully.",
                ReservationId = reservation.ReservationId,
                CustomerId = reservation.CustomerId,
                TableId = reservation.TableId,
                ReservationDateTime = reservation.ReservationDateTime,
                NumberOfGuests = reservation.NumberOfGuests,
                Status = reservation.Status
            });
        }

        // =====================================
        // PUT: api/Reservations/{id}/status
        // Update reservation status
        // =====================================
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateReservationStatus(
            int id,
            UpdateReservationStatusRequest request)
        {
            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
            {
                return NotFound("Reservation not found.");
            }

            var validStatuses = new[]
            {
                "Pending",
                "Confirmed",
                "Cancelled",
                "Completed"
            };

            if (request == null ||
                string.IsNullOrWhiteSpace(request.Status) ||
                !validStatuses.Contains(request.Status))
            {
                _logger.LogWarning(
                    "Invalid status requested for reservation {ReservationId}.",
                    id);

                return BadRequest("Invalid reservation status.");
            }

            reservation.Status = request.Status;

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reservation {ReservationId} status changed to {Status}.",
                reservation.ReservationId,
                reservation.Status);

            return Ok(new
            {
                Message = "Reservation status updated successfully.",
                ReservationId = reservation.ReservationId,
                Status = reservation.Status
            });
        }

        // =====================================
        // PUT: api/Reservations/{id}/cancel
        // Cancel reservation
        // =====================================
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelReservation(int id)
        {
            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
            {
                return NotFound("Reservation not found.");
            }

            if (reservation.Status == "Cancelled")
            {
                return BadRequest("Reservation is already cancelled.");
            }

            reservation.Status = "Cancelled";

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reservation {ReservationId} cancelled successfully.",
                reservation.ReservationId);

            return Ok(new
            {
                Message = "Reservation cancelled successfully.",
                ReservationId = reservation.ReservationId,
                Status = reservation.Status
            });
        }

        // =====================================
        // DELETE: api/Reservations/1
        // Delete reservation
        // =====================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReservation(int id)
        {
            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
            {
                return NotFound("Reservation not found.");
            }

            _context.Reservations.Remove(reservation);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reservation {ReservationId} deleted successfully.", id);

            return Ok("Reservation deleted successfully.");
        }
    }
}
