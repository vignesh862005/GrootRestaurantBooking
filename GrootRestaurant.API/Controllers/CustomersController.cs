
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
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
        public async Task<IActionResult> GetCustomers()
        {
            var customers = await _context.Customers
                .ToListAsync();

            return Ok(customers);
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

            return Ok(customer);
        }

        // =====================================
        // POST: api/Customers
        // Create customer
        // =====================================
        [HttpPost]
        public async Task<IActionResult> CreateCustomer(
            Customer customer)
        {
            if (string.IsNullOrWhiteSpace(customer.FullName) ||
                string.IsNullOrWhiteSpace(customer.Email) ||
                string.IsNullOrWhiteSpace(customer.PhoneNumber))
            {
                return BadRequest(
                    "All customer details are required.");
            }

            bool emailExists = await _context.Customers
                .AnyAsync(c => c.Email == customer.Email);

            if (emailExists)
            {
                return BadRequest("Email already exists.");
            }

            customer.CustomerId = 0;
            customer.CreatedAt = DateTime.UtcNow;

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
            Customer updatedCustomer)
        {
            var customer = await _context.Customers
                .FindAsync(id);

            if (customer == null)
            {
                return NotFound("Customer not found.");
            }

            if (string.IsNullOrWhiteSpace(updatedCustomer.FullName) ||
                string.IsNullOrWhiteSpace(updatedCustomer.Email) ||
                string.IsNullOrWhiteSpace(updatedCustomer.PhoneNumber))
            {
                return BadRequest(
                    "All customer details are required.");
            }

            bool emailExists = await _context.Customers
                .AnyAsync(c =>
                    c.CustomerId != id &&
                    c.Email == updatedCustomer.Email);

            if (emailExists)
            {
                return BadRequest("Email already exists.");
            }

            customer.FullName = updatedCustomer.FullName;
            customer.Email = updatedCustomer.Email;
            customer.PhoneNumber = updatedCustomer.PhoneNumber;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Customer updated successfully.",
                Customer = customer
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

            return Ok(customer.Reservations);
        }
    }
}
