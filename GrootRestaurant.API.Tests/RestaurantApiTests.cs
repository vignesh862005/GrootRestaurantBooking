using GrootRestaurant.API.Controllers;
using GrootRestaurant.API.Data;
using GrootRestaurant.API.DTOs.Customers;
using GrootRestaurant.API.DTOs.DiningRooms;
using GrootRestaurant.API.DTOs.Reservations;
using GrootRestaurant.API.DTOs.RestaurantTables;
using GrootRestaurant.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GrootRestaurant.API.Tests;

public sealed class RestaurantApiTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task CreateCustomer_ReturnsCreated()
    {
        await using var context = CreateContext();
        var controller = new CustomersController(context);

        var result = await controller.CreateCustomer(new CreateCustomerDto
        {
            FullName = "Ada Lovelace",
            Email = "ada@example.com",
            PhoneNumber = "+1 555 0100"
        });

        Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(1, await context.Customers.CountAsync());
    }

    [Fact]
    public async Task CreateDiningRoom_ReturnsCreated()
    {
        await using var context = CreateContext();
        var controller = new DiningRoomsController(context);

        var result = await controller.CreateDiningRoom(new CreateDiningRoomDto
        {
            RoomName = "Main Room",
            Capacity = 50,
            Description = "Main dining area"
        });

        Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal("Main Room", (await context.DiningRooms.SingleAsync()).RoomName);
    }

    [Fact]
    public async Task CreateTable_RejectsCapacityBeyondDiningRoom()
    {
        await using var context = CreateContext();
        context.DiningRooms.Add(new DiningRoom
        {
            RoomName = "Small Room",
            Capacity = 4,
            Description = string.Empty,
            IsActive = true
        });
        await context.SaveChangesAsync();
        var roomId = await context.DiningRooms.Select(room => room.DiningRoomId).SingleAsync();
        var controller = new RestaurantTablesController(context);

        var result = await controller.CreateRestaurantTable(new CreateRestaurantTableDto
        {
            TableNumber = "T1",
            Capacity = 6,
            Location = "Center",
            DiningRoomId = roomId
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(context.RestaurantTables);
    }

    [Fact]
    public async Task CreateReservation_RejectsGuestsAboveTableCapacity()
    {
        await using var context = CreateContext();
        var customer = new Customer
        {
            FullName = "Grace Hopper",
            Email = "grace@example.com",
            PhoneNumber = "+1 555 0101",
            CreatedAt = DateTime.UtcNow
        };
        var room = new DiningRoom
        {
            RoomName = "Dining Room",
            Capacity = 20,
            Description = string.Empty,
            IsActive = true
        };
        context.Customers.Add(customer);
        context.DiningRooms.Add(room);
        await context.SaveChangesAsync();
        var table = new RestaurantTable
        {
            TableNumber = "T1",
            Capacity = 2,
            Location = "Window",
            IsActive = true,
            DiningRoomId = room.DiningRoomId
        };
        context.RestaurantTables.Add(table);
        await context.SaveChangesAsync();
        var controller = new ReservationsController(context, NullLogger<ReservationsController>.Instance);

        var result = await controller.CreateReservation(new CreateReservationDto
        {
            CustomerId = customer.CustomerId,
            TableId = table.TableId,
            ReservationDateTime = DateTime.UtcNow.AddDays(1),
            NumberOfGuests = 4
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(context.Reservations);
    }
}
