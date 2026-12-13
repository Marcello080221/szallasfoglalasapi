using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Data
{
    public static class HotelDataSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            if (!await context.RoomTypes.AnyAsync())
            {
                context.RoomTypes.AddRange(
                    new RoomType
                    {
                        Name = "Egyagyas",
                        Capacity = 1,
                        PricePerNight = 12000,
                        Description = "Egy szemelyes szoba"
                    },
                    new RoomType
                    {
                        Name = "Ketagyas",
                        Capacity = 2,
                        PricePerNight = 20000,
                        Description = "Ket szemelyes szoba"
                    },
                    new RoomType
                    {
                        Name = "Csaladi",
                        Capacity = 4,
                        PricePerNight = 32000,
                        Description = "Negy szemelyes szoba"
                    }
                );

                await context.SaveChangesAsync();
            }

            if (!await context.Rooms.AnyAsync())
            {
                var single = await context.RoomTypes
                    .FirstAsync(x => x.Name == "Egyagyas");

                var doubleRoom = await context.RoomTypes
                    .FirstAsync(x => x.Name == "Ketagyas");

                var family = await context.RoomTypes
                    .FirstAsync(x => x.Name == "Csaladi");

                context.Rooms.AddRange(
                    new Room { Number = "101", Floor = 1, RoomTypeId = single.Id },
                    new Room { Number = "102", Floor = 1, RoomTypeId = single.Id },
                    new Room { Number = "103", Floor = 1, RoomTypeId = doubleRoom.Id },
                    new Room { Number = "104", Floor = 1, RoomTypeId = doubleRoom.Id },
                    new Room { Number = "201", Floor = 2, RoomTypeId = doubleRoom.Id },
                    new Room { Number = "202", Floor = 2, RoomTypeId = doubleRoom.Id },
                    new Room { Number = "203", Floor = 2, RoomTypeId = family.Id },
                    new Room { Number = "204", Floor = 2, RoomTypeId = family.Id, IsActive = false }
                );

                await context.SaveChangesAsync();
            }

            if (!await context.Guests.AnyAsync())
            {
                context.Guests.AddRange(
                    new Guest
                    {
                        Name = "Kovacs Peter",
                        Email = "peter@example.com"
                    },
                    new Guest
                    {
                        Name = "Nagy Anna",
                        Email = "anna@example.com"
                    },
                    new Guest
                    {
                        Name = "Szabo David",
                        Email = "david@example.com"
                    },
                    new Guest
                    {
                        Name = "Kiss Eszter",
                        Email = "eszter@example.com"
                    },
                    new Guest
                    {
                        Name = "Varga Adam",
                        Email = "adam@example.com"
                    }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}
