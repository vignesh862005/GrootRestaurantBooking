
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;
using GrootRestaurant.API.DTOs.Customers;
using GrootRestaurant.API.DTOs.Reservations;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class CustomersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =====================================
        // GET: api/Customers
        // Get all customers
        // =====================================
        [HttpGet]
        public async Task<IActionResult> GetCustomers(
            int pageNumber = 1,
            int pageSize = 10,
            string sortBy = "id",
            bool descending = false)
        {
            if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest("pageNumber must be at least 1 and pageSize must be between 1 and 100.");
            }

            var query = _context.Customers.AsNoTracking();
            query = sortBy.ToLowerInvariant() switch
            {
                "name" or "fullname" => descending ? query.OrderByDescending(c => c.FullName) : query.OrderBy(c => c.FullName),
                "email" => descending ? query.OrderByDescending(c => c.Email) : query.OrderBy(c => c.Email),
                "createdat" => descending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
                "id" => descending ? query.OrderByDescending(c => c.CustomerId) : query.OrderBy(c => c.CustomerId),
                _ => null
            };
            if (query == null)
            {
                return BadRequest("Unsupported customer sort field.");
            }

            var totalCount = await query.CountAsync();
            var customers = await query.Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(customer => new CustomerResponseDto(
                    customer.CustomerId,
                    customer.FullName,
                    customer.Email,
                    customer.PhoneNumber,
                    customer.CreatedAt))
                .ToListAsync();

            return Ok(new { Items = customers, PageNumber = pageNumber, PageSize = pageSize, TotalCount = totalCount });
        }

        // =====================================
        // GET: api/Customers/1
        // Get customer by ID
        // =====================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCustomer(int id)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == id);

            if (customer == null)
            {
                return NotFound("Customer not found.");
            }

            return Ok(new CustomerResponseDto(
                customer.CustomerId,
                customer.FullName,
                customer.Email,
                customer.PhoneNumber,
                customer.CreatedAt));
        }

        // =====================================
        // POST: api/Customers
        // Create customer
        // =====================================
        [HttpPost]
        public async Task<IActionResult> CreateCustomer(
            CreateCustomerDto request)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(normalizedEmail) ||
                string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                return BadRequest(
                    "All customer details are required.");
            }

            bool emailExists = await _context.Customers
                .AnyAsync(c => c.Email.ToLower() == normalizedEmail);

            if (emailExists)
            {
                return BadRequest("Email already exists.");
            }

            var customer = new Customer
            {
                FullName = request.FullName.Trim(),
                Email = normalizedEmail,
                PhoneNumber = request.PhoneNumber.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Customers.Add(customer);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCustomer),
                new { id = customer.CustomerId },
                customer);
        }

        // =====================================
        // PUT: api/Customers/1
        // Update customer
        // =====================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCustomer(
            int id,
            UpdateCustomerDto request)
        {
            var customer = await _context.Customers
                .FindAsync(id);

            if (customer == null)
            {
                return NotFound("Customer not found.");
            }

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(normalizedEmail) ||
                string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                return BadRequest(
                    "All customer details are required.");
            }

            bool emailExists = await _context.Customers
                .AnyAsync(c =>
                    c.CustomerId != id &&
                    c.Email.ToLower() == normalizedEmail);

            if (emailExists)
            {
                return BadRequest("Email already exists.");
            }

            customer.FullName = request.FullName.Trim();
            customer.Email = normalizedEmail;
            customer.PhoneNumber = request.PhoneNumber.Trim();

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Customer updated successfully.",
                Customer = new CustomerResponseDto(
                    customer.CustomerId,
                    customer.FullName,
                    customer.Email,
                    customer.PhoneNumber,
                    customer.CreatedAt)
            });
        }

        // =====================================
        // DELETE: api/Customers/1
        // Delete customer
        // =====================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCustomer(int id)
        {
            var customer = await _context.Customers
                .FindAsync(id);

            if (customer == null)
            {
                return NotFound("Customer not found.");
            }

            bool hasReservations = await _context.Reservations
                .AnyAsync(r => r.CustomerId == id);

            if (hasReservations)
            {
                return BadRequest(
                    "Customer has reservations. Cannot delete.");
            }

            _context.Customers.Remove(customer);

            await _context.SaveChangesAsync();

            return Ok("Customer deleted successfully.");
        }
        // GET: api/Customers/1/reservations
        [HttpGet("{id}/reservations")]
        public async Task<IActionResult> GetCustomerReservations(int id)
        {
            var customer = await _context.Customers
                .Include(c => c.Reservations)
                .FirstOrDefaultAsync(c => c.CustomerId == id);

            if (customer == null)
            {
                return NotFound("Customer not found.");
            }

            return Ok(customer.Reservations.Select(reservation =>
                new ReservationResponseDto(
                    reservation.ReservationId,
                    reservation.CustomerId,
                    customer.FullName,
                    reservation.TableId,
                    reservation.RestaurantTable?.TableNumber,
                    reservation.ReservationDateTime,
                    reservation.NumberOfGuests,
                    reservation.Status,
                    reservation.CreatedAt)));
        }
    }
}
