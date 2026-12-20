namespace Reservo.Persistence;

public sealed class Building
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public List<Room> Rooms { get; set; } = [];
}

public sealed class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;

    public int BuildingId { get; set; }
    public Building Building { get; set; } = null!;

    public List<Equipment> Equipments { get; set; } = [];
    public List<Booking> Bookings { get; set; } = [];
}

public sealed class Equipment
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Room> Rooms { get; set; } = [];
}

public sealed class Booking
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public int Attendees { get; set; }

    /// <summary>
    /// Identifiant Keycloak (claim <c>preferred_username</c>). Le realm n'autorise
    /// pas la modification du nom d'utilisateur, il est donc stable.
    /// </summary>
    public string OwnerUsername { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelledBy { get; set; }

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
}
