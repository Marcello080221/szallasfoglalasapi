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
        }
    }
}