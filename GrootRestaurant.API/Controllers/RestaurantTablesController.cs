
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;
using GrootRestaurant.API.DTOs.RestaurantTables;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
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
        public async Task<ActionResult<IEnumerable<RestaurantTable>>> GetTables(
            int pageNumber = 1,
            int pageSize = 10,
            string sortBy = "id",
            bool descending = false)
        {
            if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest("pageNumber must be at least 1 and pageSize must be between 1 and 100.");
            }

            var query = _context.RestaurantTables.AsNoTracking();
            query = sortBy.ToLowerInvariant() switch
            {
                "tablenumber" or "number" => descending ? query.OrderByDescending(t => t.TableNumber) : query.OrderBy(t => t.TableNumber),
                "capacity" => descending ? query.OrderByDescending(t => t.Capacity) : query.OrderBy(t => t.Capacity),
                "location" => descending ? query.OrderByDescending(t => t.Location) : query.OrderBy(t => t.Location),
                "id" => descending ? query.OrderByDescending(t => t.TableId) : query.OrderBy(t => t.TableId),
                _ => null
            };
            if (query == null)
            {
                return BadRequest("Unsupported restaurant table sort field.");
            }

            var totalCount = await query.CountAsync();
            var tables = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize)
                .Select(table => new RestaurantTableResponseDto(
                    table.TableId,
                    table.TableNumber,
                    table.Capacity,
                    table.Location,
                    table.IsActive,
                    table.DiningRoomId))
                .ToListAsync();

            return Ok(new { Items = tables, PageNumber = pageNumber, PageSize = pageSize, TotalCount = totalCount });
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

            return Ok(new RestaurantTableResponseDto(
                table.TableId,
                table.TableNumber,
                table.Capacity,
                table.Location,
                table.IsActive,
                table.DiningRoomId));
        }

        // POST: api/RestaurantTables
        // Create a new restaurant table

        [HttpPost]
        public async Task<ActionResult<RestaurantTable>> CreateRestaurantTable(
            CreateRestaurantTableDto request)
        {
            // Check duplicate table number
            bool exists = await _context.RestaurantTables
                .AnyAsync(t => t.TableNumber == request.TableNumber);

            if (exists)
                return BadRequest("Table number already exists.");

            // Check whether dining room exists and is active
            var diningRoom = await _context.DiningRooms
                .FirstOrDefaultAsync(d =>
                    d.DiningRoomId == request.DiningRoomId &&
                    d.IsActive);

            if (diningRoom == null)
                return BadRequest("Invalid or inactive dining room.");
            // Calculate existing table capacity
            int currentCapacity = await _context.RestaurantTables
                .Where(t => t.DiningRoomId == request.DiningRoomId)
                .SumAsync(t => t.Capacity);

            // Check room capacity
            if (currentCapacity + request.Capacity > diningRoom.Capacity)
            {
                return BadRequest(
                    "Dining room capacity exceeded. Cannot add this table.");
            }
            var table = new RestaurantTable
            {
                TableNumber = request.TableNumber.Trim(),
                Capacity = request.Capacity,
                Location = request.Location.Trim(),
                IsActive = request.IsActive,
                DiningRoomId = request.DiningRoomId
            };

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
                UpdateRestaurantTableDto request)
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
                    t.TableNumber == request.TableNumber);

            if (duplicate)
            {
                return BadRequest("Another table already uses this table number.");
            }

            // Check dining room exists and is active
            var diningRoom = await _context.DiningRooms
                .FirstOrDefaultAsync(d =>
                    d.DiningRoomId == request.DiningRoomId &&
                    d.IsActive);

            if (diningRoom == null)
            {
                return BadRequest("Invalid or inactive dining room.");
            }// Calculate capacity excluding the current table
            int currentCapacity = await _context.RestaurantTables
                .Where(t =>
                    t.DiningRoomId == request.DiningRoomId &&
                    t.TableId != id)
                .SumAsync(t => t.Capacity);

            // Check room capacity
            if (currentCapacity + request.Capacity > diningRoom.Capacity)
            {
                return BadRequest(
                    "Dining room capacity exceeded. Cannot update this table.");
            }

            // Update table details
            table.TableNumber = request.TableNumber.Trim();
            table.Capacity = request.Capacity;
            table.Location = request.Location.Trim();
            table.IsActive = request.IsActive;

            // Update dining room relationship
            table.DiningRoomId = request.DiningRoomId;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Restaurant table updated successfully.",
                Table = new RestaurantTableResponseDto(
                    table.TableId,
                    table.TableNumber,
                    table.Capacity,
                    table.Location,
                    table.IsActive,
                    table.DiningRoomId)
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
