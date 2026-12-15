using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<RoomType> RoomTypes { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Guest> Guests { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Review> Reviews { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RoomType>()
                .HasIndex(x => x.Name).IsUnique();

            modelBuilder.Entity<Room>()
                .HasIndex(x => x.Number).IsUnique();

            modelBuilder.Entity<Guest>()
                .HasIndex(x => x.Email).IsUnique();

            modelBuilder.Entity<Review>()
                .HasIndex(x => x.BookingId).IsUnique();

            modelBuilder.Entity<Room>()
                .HasOne(x => x.RoomType)
                .WithMany()
                .HasForeignKey(x => x.RoomTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(x => x.Room)
                .WithMany()
                .HasForeignKey(x => x.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(x => x.Guest)
                .WithMany()
                .HasForeignKey(x => x.GuestId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Review>()
                .HasOne(x => x.Booking)
                .WithOne()
                .HasForeignKey<Review>(x => x.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RoomType>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_RoomType_Capacity",
                    "Capacity BETWEEN 1 AND 10");

                t.HasCheckConstraint("CK_RoomType_Price",
                    "CAST(PricePerNight AS REAL) > 0");

                t.HasCheckConstraint("CK_RoomType_Name",
                    "length(trim(Name)) BETWEEN 1 AND 50");
            });

            modelBuilder.Entity<Room>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_Room_Number",
                    "length(trim(Number)) > 0");
            });

            modelBuilder.Entity<Guest>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_Guest_Name",
                    "length(trim(Name)) BETWEEN 1 AND 100");

                t.HasCheckConstraint("CK_Guest_Email",
                    "length(trim(Email)) > 0");
            });

            modelBuilder.Entity<Booking>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_Booking_Dates",
                    "CheckOut > CheckIn");

                t.HasCheckConstraint("CK_Booking_Guests",
                    "NumberOfGuests >= 1");

                t.HasCheckConstraint("CK_Booking_Price",
                    "CAST(TotalPrice AS REAL) >= 0");

                t.HasCheckConstraint("CK_Booking_Status",
                    "Status BETWEEN 0 AND 4");
            });

            modelBuilder.Entity<Review>().ToTable(t =>
            {
                t.HasCheckConstraint("CK_Review_Rating",
                    "Rating BETWEEN 1 AND 5");
            });
        }
    }
}
