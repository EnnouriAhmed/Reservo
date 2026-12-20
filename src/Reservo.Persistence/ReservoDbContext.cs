using Microsoft.EntityFrameworkCore;

namespace Reservo.Persistence;

public sealed class ReservoDbContext(DbContextOptions<ReservoDbContext> options)
    : DbContext(options)
{
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Building>(building =>
        {
            building.Property(b => b.Name).HasMaxLength(60).IsRequired();
            building.Property(b => b.Address).HasMaxLength(200).IsRequired();
            building.HasIndex(b => b.Name).IsUnique();
        });

        modelBuilder.Entity<Room>(room =>
        {
            room.Property(r => r.Name).HasMaxLength(60).IsRequired();
            room.Property(r => r.Description).HasMaxLength(500).IsRequired();
            room.HasIndex(r => new { r.BuildingId, r.Name }).IsUnique();

            room.HasOne(r => r.Building)
                .WithMany(b => b.Rooms)
                .HasForeignKey(r => r.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);

            // Table d'association salle <-> équipement (plusieurs à plusieurs).
            room.HasMany(r => r.Equipments)
                .WithMany(e => e.Rooms)
                .UsingEntity(join => join.ToTable("RoomEquipments"));
        });

        modelBuilder.Entity<Equipment>(equipment =>
        {
            equipment.Property(e => e.Name).HasMaxLength(60).IsRequired();
            equipment.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Booking>(booking =>
        {
            booking.Property(b => b.Title).HasMaxLength(100).IsRequired();
            booking.Property(b => b.OwnerUsername).HasMaxLength(100).IsRequired();
            booking.Property(b => b.CancelledBy).HasMaxLength(100);

            booking.HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            // Recherche de chevauchements et planning d'une salle.
            booking.HasIndex(b => new { b.RoomId, b.Start, b.End });
            booking.HasIndex(b => b.OwnerUsername);
        });
    }
}
