
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RestaurantTablesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RestaurantTablesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/RestaurantTables
        // Get all restaurant tables
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RestaurantTable>>> GetTables()
        {
            var tables = await _context.RestaurantTables.ToListAsync();

            return Ok(tables);
        }

        // GET: api/RestaurantTables/1
        // Get table by ID
        [HttpGet("{id}")]
        public async Task<ActionResult<RestaurantTable>> GetTable(int id)
        {
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.TableId == id);

            if (table == null)
            {
                return NotFound("Restaurant table not found.");
            }

            return Ok(table);
        }

        // POST: api/RestaurantTables
        // Create a new restaurant table

        [HttpPost]
        public async Task<ActionResult<RestaurantTable>> CreateRestaurantTable(
            RestaurantTable table)
        {
            // Check duplicate table number
            bool exists = await _context.RestaurantTables
                .AnyAsync(t => t.TableNumber == table.TableNumber);

            if (exists)
                return BadRequest("Table number already exists.");

            // Check whether dining room exists and is active
            var diningRoom = await _context.DiningRooms
                .FirstOrDefaultAsync(d =>
                    d.DiningRoomId == table.DiningRoomId &&
                    d.IsActive);

            if (diningRoom == null)
                return BadRequest("Invalid or inactive dining room.");
            // Calculate existing table capacity
            int currentCapacity = await _context.RestaurantTables
                .Where(t => t.DiningRoomId == table.DiningRoomId)
                .SumAsync(t => t.Capacity);

            // Check room capacity
            if (currentCapacity + table.Capacity > diningRoom.Capacity)
            {
                return BadRequest(
                    "Dining room capacity exceeded. Cannot add this table.");
            }
            // Reset generated ID
            table.TableId = 0;

            // Set relationship
            table.DiningRoom = null;

            _context.RestaurantTables.Add(table);

            await _context.SaveChangesAsync();
            return CreatedAtAction(
                nameof(GetTable),
                new { id = table.TableId },
                table);
        }


        // PUT: api/RestaurantTables/1
        // Update an existing restaurant table

        // PUT: api/RestaurantTables/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTable(
            int id,
            RestaurantTable updatedTable)
        {
            // Find existing table
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.TableId == id);

            if (table == null)
            {
                return NotFound("Restaurant table not found.");
            }

            // Check duplicate table number
            bool duplicate = await _context.RestaurantTables
                .AnyAsync(t =>
                    t.TableId != id &&
                    t.TableNumber == updatedTable.TableNumber);

            if (duplicate)
            {
                return BadRequest("Another table already uses this table number.");
            }

            // Check dining room exists and is active
            var diningRoom = await _context.DiningRooms
                .FirstOrDefaultAsync(d =>
                    d.DiningRoomId == updatedTable.DiningRoomId &&
                    d.IsActive);

            if (diningRoom == null)
            {
                return BadRequest("Invalid or inactive dining room.");
            }// Calculate capacity excluding the current table
            int currentCapacity = await _context.RestaurantTables
                .Where(t =>
                    t.DiningRoomId == updatedTable.DiningRoomId &&
                    t.TableId != id)
                .SumAsync(t => t.Capacity);

            // Check room capacity
            if (currentCapacity + updatedTable.Capacity > diningRoom.Capacity)
            {
                return BadRequest(
                    "Dining room capacity exceeded. Cannot update this table.");
            }

            // Update table details
            table.TableNumber = updatedTable.TableNumber;
            table.Capacity = updatedTable.Capacity;
            table.Location = updatedTable.Location;
            table.IsActive = updatedTable.IsActive;

            // Update dining room relationship
            table.DiningRoomId = updatedTable.DiningRoomId;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Restaurant table updated successfully.",
                Table = table
            });
        }

        // DELETE: api/RestaurantTables/1
        // Delete a restaurant table
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTable(int id)
        {
            var table = await _context.RestaurantTables
                .FirstOrDefaultAsync(t => t.TableId == id);

            if (table == null)
            {
                return NotFound("Restaurant table not found.");
            }

            // Do not delete a table that has reservations
            bool hasReservations = await _context.Reservations
                .AnyAsync(r => r.TableId == id);

            if (hasReservations)
            {
                return BadRequest(
                    "This table has reservations. Deactivate it instead of deleting it.");
            }


            _context.RestaurantTables.Remove(table);
            await _context.SaveChangesAsync();

            return Ok("Restaurant table deleted successfully.");
        }
    }
}
