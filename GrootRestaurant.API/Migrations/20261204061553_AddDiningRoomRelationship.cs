
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GrootRestaurant.API.Migrations
{
    public partial class AddDiningRoomRelationship : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RestaurantTables_DiningRooms_DiningRoomId",
                table: "RestaurantTables");

            migrationBuilder.AlterColumn<int>(
                name: "DiningRoomId",
                table: "RestaurantTables",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // Step 1: Create a default dining room if none exists
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM dbo.DiningRooms)
                BEGIN
                    INSERT INTO dbo.DiningRooms
                        (RoomName, Capacity, Description, IsActive)
                    VALUES
                        ('Main Dining Room', 200,
                         'Default dining room', 1);
                END
            ");

            // Step 2: Assign existing tables to a valid dining room
            migrationBuilder.Sql(@"
                UPDATE dbo.RestaurantTables
                SET DiningRoomId =
                    (SELECT MIN(DiningRoomId) FROM dbo.DiningRooms)
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.DiningRooms
                    WHERE dbo.DiningRooms.DiningRoomId =
                          dbo.RestaurantTables.DiningRoomId
                );
            ");

            // Step 3: Create the foreign key
            migrationBuilder.AddForeignKey(
                name: "FK_RestaurantTables_DiningRooms_DiningRoomId",
                table: "RestaurantTables",
                column: "DiningRoomId",
                principalTable: "DiningRooms",
                principalColumn: "DiningRoomId",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RestaurantTables_DiningRooms_DiningRoomId",
                table: "RestaurantTables");

            migrationBuilder.AlterColumn<int>(
                name: "DiningRoomId",
                table: "RestaurantTables",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_RestaurantTables_DiningRooms_DiningRoomId",
                table: "RestaurantTables",
                column: "DiningRoomId",
                principalTable: "DiningRooms",
                principalColumn: "DiningRoomId");
        }
    }
}
