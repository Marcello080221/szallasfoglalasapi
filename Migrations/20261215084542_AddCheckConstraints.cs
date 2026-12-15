using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SzallasfoglalasAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_RoomType_Capacity",
                table: "RoomTypes",
                sql: "Capacity BETWEEN 1 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RoomType_Name",
                table: "RoomTypes",
                sql: "length(trim(Name)) BETWEEN 1 AND 50");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RoomType_Price",
                table: "RoomTypes",
                sql: "CAST(PricePerNight AS REAL) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Room_Number",
                table: "Rooms",
                sql: "length(trim(Number)) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Review_Rating",
                table: "Reviews",
                sql: "Rating BETWEEN 1 AND 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Guest_Email",
                table: "Guests",
                sql: "length(trim(Email)) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Guest_Name",
                table: "Guests",
                sql: "length(trim(Name)) BETWEEN 1 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Booking_Dates",
                table: "Bookings",
                sql: "CheckOut > CheckIn");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Booking_Guests",
                table: "Bookings",
                sql: "NumberOfGuests >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Booking_Price",
                table: "Bookings",
                sql: "CAST(TotalPrice AS REAL) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Booking_Status",
                table: "Bookings",
                sql: "Status BETWEEN 0 AND 4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RoomType_Capacity",
                table: "RoomTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RoomType_Name",
                table: "RoomTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RoomType_Price",
                table: "RoomTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Room_Number",
                table: "Rooms");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Review_Rating",
                table: "Reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Guest_Email",
                table: "Guests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Guest_Name",
                table: "Guests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Booking_Dates",
                table: "Bookings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Booking_Guests",
                table: "Bookings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Booking_Price",
                table: "Bookings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Booking_Status",
                table: "Bookings");
        }
    }
}
