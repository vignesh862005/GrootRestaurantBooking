
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;
using GrootRestaurant.API.DTOs.Reservations;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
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
        public async Task<ActionResult<IEnumerable<Reservation>>> GetReservations(
            int pageNumber = 1,
            int pageSize = 10,
            string sortBy = "id",
            bool descending = false)
        {
            _logger.LogInformation("Getting all reservations.");

            if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest("pageNumber must be at least 1 and pageSize must be between 1 and 100.");
            }

            var query = _context.Reservations
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.RestaurantTable)
                .AsQueryable();

            query = sortBy.ToLowerInvariant() switch
            {
                "customer" or "customername" => descending ? query.OrderByDescending(r => r.Customer!.FullName) : query.OrderBy(r => r.Customer!.FullName),
                "table" or "tablenumber" => descending ? query.OrderByDescending(r => r.RestaurantTable!.TableNumber) : query.OrderBy(r => r.RestaurantTable!.TableNumber),
                "date" or "reservationdatetime" => descending ? query.OrderByDescending(r => r.ReservationDateTime) : query.OrderBy(r => r.ReservationDateTime),
                "status" => descending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
                "id" => descending ? query.OrderByDescending(r => r.ReservationId) : query.OrderBy(r => r.ReservationId),
                _ => null
            };
            if (query == null)
            {
                return BadRequest("Unsupported reservation sort field.");
            }

            var totalCount = await query.CountAsync();
            var reservations = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();

            _logger.LogInformation(
                "Retrieved {Count} reservations.",
                reservations.Count);

            return Ok(new { Items = reservations, PageNumber = pageNumber, PageSize = pageSize, TotalCount = totalCount });
        }

        // GET: api/Reservations/search
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<ReservationResponseDto>>> SearchReservations(
            string? customerName = null,
            DateTime? reservationDate = null,
            string? tableNumber = null,
            string? status = null)
        {
            var query = _context.Reservations
                .AsNoTracking()
                .Include(reservation => reservation.Customer)
                .Include(reservation => reservation.RestaurantTable)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(customerName))
            {
                query = query.Where(reservation =>
                    reservation.Customer != null &&
                    reservation.Customer.FullName.Contains(customerName));
            }

            if (reservationDate.HasValue)
            {
                var dayStart = reservationDate.Value.Date;
                var dayEnd = dayStart.AddDays(1);
                query = query.Where(reservation =>
                    reservation.ReservationDateTime >= dayStart &&
                    reservation.ReservationDateTime < dayEnd);
            }

            if (!string.IsNullOrWhiteSpace(tableNumber))
            {
                query = query.Where(reservation =>
                    reservation.RestaurantTable != null &&
                    reservation.RestaurantTable.TableNumber.Contains(tableNumber));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(reservation => reservation.Status == status);
            }

            var results = await query
                .OrderBy(reservation => reservation.ReservationDateTime)
                .Select(reservation => new ReservationResponseDto(
                    reservation.ReservationId,
                    reservation.CustomerId,
                    reservation.Customer == null ? null : reservation.Customer.FullName,
                    reservation.TableId,
                    reservation.RestaurantTable == null ? null : reservation.RestaurantTable.TableNumber,
                    reservation.ReservationDateTime,
                    reservation.NumberOfGuests,
                    reservation.Status,
                    reservation.CreatedAt))
                .ToListAsync();

            return Ok(results);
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

            return Ok(new ReservationResponseDto(
                reservation.ReservationId,
                reservation.CustomerId,
                reservation.Customer?.FullName,
                reservation.TableId,
                reservation.RestaurantTable?.TableNumber,
                reservation.ReservationDateTime,
                reservation.NumberOfGuests,
                reservation.Status,
                reservation.CreatedAt));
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
            CreateReservationDto request)
        {
            _logger.LogInformation(
                "Creating reservation for customer {CustomerId}.",
                request.CustomerId);

            if (request.ReservationDateTime <= DateTime.UtcNow)
            {
                _logger.LogWarning("Invalid reservation details.");

                return BadRequest("Invalid reservation details.");
            }

            var customer = await _context.Customers
                .FindAsync(request.CustomerId);

            if (customer == null)
            {
                return BadRequest("Customer does not exist.");
            }

            var table = await _context.RestaurantTables
                .FindAsync(request.TableId);

            if (table == null)
            {
                return BadRequest("Restaurant table does not exist.");
            }

            if (!table.IsActive)
            {
                return BadRequest("Restaurant table is not active.");
            }

            if (request.NumberOfGuests > table.Capacity)
            {
                return BadRequest(
                    "Number of guests exceeds table capacity.");
            }

            DateTime newStartTime = request.ReservationDateTime;
            DateTime newEndTime = newStartTime.AddHours(1);

            bool isAlreadyBooked = await _context.Reservations
                .AnyAsync(r =>
                    r.TableId == request.TableId &&
                    r.Status != "Cancelled" &&
                    r.ReservationDateTime > newStartTime.AddHours(-1) &&
                    r.ReservationDateTime < newEndTime);

            if (isAlreadyBooked)
            {
                return BadRequest(
                    "Restaurant table is already booked during this time.");
            }

            var reservation = new Reservation
            {
                CustomerId = request.CustomerId,
                TableId = request.TableId,
                ReservationDateTime = request.ReservationDateTime,
                NumberOfGuests = request.NumberOfGuests,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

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
            UpdateReservationDto request)
        {
            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
            {
                return NotFound("Reservation not found.");
            }

            if (request.ReservationDateTime <= DateTime.UtcNow)
            {
                return BadRequest("Invalid reservation details.");
            }

            var customer = await _context.Customers
                .FindAsync(request.CustomerId);

            if (customer == null)
            {
                return BadRequest("Customer does not exist.");
            }

            var table = await _context.RestaurantTables
                .FindAsync(request.TableId);

            if (table == null || !table.IsActive)
            {
                return BadRequest(
                    "Restaurant table does not exist or is inactive.");
            }

            if (request.NumberOfGuests > table.Capacity)
            {
                return BadRequest(
                    "Number of guests exceeds table capacity.");
            }

            DateTime newStartTime = request.ReservationDateTime;
            DateTime newEndTime = newStartTime.AddHours(1);

            bool isAlreadyBooked = await _context.Reservations
                .AnyAsync(r =>
                    r.ReservationId != id &&
                    r.TableId == request.TableId &&
                    r.Status != "Cancelled" &&
                    r.ReservationDateTime > newStartTime.AddHours(-1) &&
                    r.ReservationDateTime < newEndTime);

            if (isAlreadyBooked)
            {
                return BadRequest(
                    "Restaurant table is already booked during this time.");
            }

            reservation.CustomerId = request.CustomerId;
            reservation.TableId = request.TableId;
            reservation.ReservationDateTime =
                request.ReservationDateTime;
            reservation.NumberOfGuests =
                request.NumberOfGuests;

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
