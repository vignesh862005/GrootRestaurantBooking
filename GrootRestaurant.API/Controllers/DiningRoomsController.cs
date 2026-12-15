
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Models;
using GrootRestaurant.API.Data;

namespace GrootRestaurant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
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
        public async Task<ActionResult<IEnumerable<DiningRoom>>> GetDiningRooms()
        {
            var rooms = await _context.DiningRooms
                .Include(d => d.Tables)
                .ToListAsync();

            return Ok(rooms);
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

            return Ok(room);
        }

        // POST: api/DiningRooms
        // Create a new dining room
        [HttpPost]
        public async Task<ActionResult<DiningRoom>> CreateDiningRoom(
            DiningRoom room)
        {
            bool exists = await _context.DiningRooms
                .AnyAsync(d => d.RoomName == room.RoomName);

            if (exists)
            {
                return BadRequest("Dining room name already exists.");
            }

            room.DiningRoomId = 0;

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
            DiningRoom updatedRoom)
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
                    d.RoomName == updatedRoom.RoomName);

            if (duplicate)
            {
                return BadRequest("Dining room name already exists.");
            }

            room.RoomName = updatedRoom.RoomName;
            room.Capacity = updatedRoom.Capacity;
            room.Description = updatedRoom.Description;
            room.IsActive = updatedRoom.IsActive;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Dining room updated successfully.",
                DiningRoom = room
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
