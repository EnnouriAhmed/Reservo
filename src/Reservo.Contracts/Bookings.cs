namespace Reservo.Contracts;

/// <summary>
/// Les heures sont des heures « murales » locales au site (Europe/Paris),
/// sans fuseau : toutes les salles sont sur le même site.
/// </summary>
public sealed class CreateBookingRequest
{
    public int RoomId { get; set; }
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public int Attendees { get; set; } = 1;
}

public sealed record BookingResponse(
    int Id,
    int RoomId,
    string RoomName,
    string BuildingName,
    string Title,
    DateTime Start,
    DateTime End,
    int Attendees,
    string OwnerUsername,
    bool IsCancelled,
    DateTime CreatedAt);

public sealed record RoomOccupancyResponse(
    int RoomId,
    string RoomName,
    int BookingCount,
    double BookedHours,
    double OccupancyRate);

public static class BookingRules
{
    public static readonly TimeOnly OpeningTime = new(7, 0);
    public static readonly TimeOnly ClosingTime = new(21, 0);
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);
    public const int MaxDaysInAdvance = 90;
    public const int SlotMinutes = 15;

    /// <summary>Heures ouvrées par jour, base du taux d'occupation.</summary>
    public static double OpenHoursPerDay =>
        (ClosingTime - OpeningTime).TotalHours;
}
