
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;
using GrootRestaurant.API.DTOs.DiningRooms;
using GrootRestaurant.API.DTOs.RestaurantTables;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class DiningRoomsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DiningRoomsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/DiningRooms
        // Get all dining rooms with their tables
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DiningRoom>>> GetDiningRooms(
            int pageNumber = 1,
            int pageSize = 10,
            string sortBy = "id",
            bool descending = false)
        {
            if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest("pageNumber must be at least 1 and pageSize must be between 1 and 100.");
            }

            var query = _context.DiningRooms.AsNoTracking().Include(d => d.Tables).AsQueryable();
            query = sortBy.ToLowerInvariant() switch
            {
                "name" or "roomname" => descending ? query.OrderByDescending(d => d.RoomName) : query.OrderBy(d => d.RoomName),
                "capacity" => descending ? query.OrderByDescending(d => d.Capacity) : query.OrderBy(d => d.Capacity),
                "id" => descending ? query.OrderByDescending(d => d.DiningRoomId) : query.OrderBy(d => d.DiningRoomId),
                _ => null
            };
            if (query == null)
            {
                return BadRequest("Unsupported dining room sort field.");
            }

            var totalCount = await query.CountAsync();
            var rooms = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize)
                .Select(room => new DiningRoomResponseDto(
                    room.DiningRoomId,
                    room.RoomName,
                    room.Capacity,
                    room.Description,
                    room.IsActive,
                    room.Tables.Select(table => new RestaurantTableResponseDto(
                        table.TableId,
                        table.TableNumber,
                        table.Capacity,
                        table.Location,
                        table.IsActive,
                        table.DiningRoomId)).ToList()))
                .ToListAsync();

            return Ok(new { Items = rooms, PageNumber = pageNumber, PageSize = pageSize, TotalCount = totalCount });
        }

        // GET: api/DiningRooms/1
        // Get dining room by ID
        [HttpGet("{id}")]
        public async Task<ActionResult<DiningRoom>> GetDiningRoom(int id)
        {
            var room = await _context.DiningRooms
                .Include(d => d.Tables)
                .FirstOrDefaultAsync(d => d.DiningRoomId == id);

            if (room == null)
            {
                return NotFound("Dining room not found.");
            }

            return Ok(new DiningRoomResponseDto(
                room.DiningRoomId,
                room.RoomName,
                room.Capacity,
                room.Description,
                room.IsActive,
                room.Tables.Select(table => new RestaurantTableResponseDto(
                    table.TableId,
                    table.TableNumber,
                    table.Capacity,
                    table.Location,
                    table.IsActive,
                    table.DiningRoomId)).ToList()));
        }

        // POST: api/DiningRooms
        // Create a new dining room
        [HttpPost]
        public async Task<ActionResult<DiningRoom>> CreateDiningRoom(
            CreateDiningRoomDto request)
        {
            bool exists = await _context.DiningRooms
                .AnyAsync(d => d.RoomName == request.RoomName);

            if (exists)
            {
                return BadRequest("Dining room name already exists.");
            }

            var room = new DiningRoom
            {
                RoomName = request.RoomName.Trim(),
                Capacity = request.Capacity,
                Description = request.Description.Trim(),
                IsActive = request.IsActive
            };

            // Tables are added separately through RestaurantTables API
            room.Tables = new List<RestaurantTable>();

            _context.DiningRooms.Add(room);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetDiningRoom),
                new { id = room.DiningRoomId },
                room);
        }

        // PUT: api/DiningRooms/1
        // Update an existing dining room
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDiningRoom(
            int id,
            UpdateDiningRoomDto request)
        {
            var room = await _context.DiningRooms
                .FirstOrDefaultAsync(d => d.DiningRoomId == id);

            if (room == null)
            {
                return NotFound("Dining room not found.");
            }

            bool duplicate = await _context.DiningRooms
                .AnyAsync(d =>
                    d.DiningRoomId != id &&
                    d.RoomName == request.RoomName);

            if (duplicate)
            {
                return BadRequest("Dining room name already exists.");
            }

            room.RoomName = request.RoomName.Trim();
            room.Capacity = request.Capacity;
            room.Description = request.Description.Trim();
            room.IsActive = request.IsActive;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Dining room updated successfully.",
                DiningRoom = new DiningRoomResponseDto(
                    room.DiningRoomId,
                    room.RoomName,
                    room.Capacity,
                    room.Description,
                    room.IsActive,
                    Array.Empty<RestaurantTableResponseDto>())
            });
        }

        // DELETE: api/DiningRooms/1
        // Delete a dining room
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDiningRoom(int id)
        {
            var room = await _context.DiningRooms
                .FirstOrDefaultAsync(d => d.DiningRoomId == id);

            if (room == null)
            {
                return NotFound("Dining room not found.");
            }

            bool hasTables = await _context.RestaurantTables
                .AnyAsync(t => t.DiningRoomId == id);

            if (hasTables)
            {
                return BadRequest(
                    "This dining room contains tables. Move or remove its tables first.");
            }

            _context.DiningRooms.Remove(room);

            await _context.SaveChangesAsync();

            return Ok("Dining room deleted successfully.");
        }
    }
}
