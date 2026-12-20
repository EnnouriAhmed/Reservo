using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Reservo.ApiService.Common;
using Reservo.ApiService.Services;
using Reservo.Contracts;
using Reservo.Persistence;

namespace Reservo.ApiService.Endpoints;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var bookings = app.MapGroup("/api/bookings").WithTags("Réservations");

        // Membre connecté
        bookings.MapGet("/mine", GetMineAsync).RequireAuthorization(AppPolicies.Member);
        bookings.MapPost("", CreateAsync).RequireAuthorization(AppPolicies.Member);
        bookings.MapDelete("/{id:int}", CancelAsync).RequireAuthorization(AppPolicies.Member);

        // Gestionnaire
        bookings.MapGet("", GetAllAsync).RequireAuthorization(AppPolicies.Manager);

        app.MapGet("/api/stats/occupancy", GetOccupancyAsync)
            .WithTags("Statistiques")
            .RequireAuthorization(AppPolicies.Manager);

        return app;
    }

    private static async Task<List<BookingResponse>> GetMineAsync(
        ClaimsPrincipal user, ReservoDbContext db, CancellationToken ct)
    {
        var username = user.GetUsername();
        // Tri sur l'entité, avant la projection : EF ne traduit pas un tri sur un DTO construit par constructeur.
        var query = db.Bookings.AsNoTracking()
            .Where(b => b.OwnerUsername == username)
            .OrderByDescending(b => b.Start);
        return await Project(query).ToListAsync(ct);
    }

    private static async Task<IResult> CreateAsync(
        CreateBookingRequest request, ClaimsPrincipal user, BookingService bookings, CancellationToken ct)
    {
        var result = await bookings.CreateAsync(request, user.GetUsername(), ct);
        return result.IsSuccess
            ? Results.Created($"/api/bookings/{result.Value.Id}", result.Value)
            : result.Error.ToProblem();
    }

    private static async Task<IResult> CancelAsync(
        int id, ClaimsPrincipal user, BookingService bookings, CancellationToken ct)
    {
        var result = await bookings.CancelAsync(id, user.GetUsername(), user.IsManager(), ct);
        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }

    /// <summary>Toutes les réservations dont le début est dans [from, to[ (7 jours par défaut).</summary>
    private static async Task<IResult> GetAllAsync(
        DateOnly? from, DateOnly? to, int? roomId, bool? includeCancelled,
        ReservoDbContext db, TimeProvider time, CancellationToken ct)
    {
        var (start, end, error) = ResolvePeriod(from, to, time);
        if (error is not null)
            return error;

        var query = db.Bookings.AsNoTracking().Where(b => b.Start >= start && b.Start < end);
        if (roomId is int room)
            query = query.Where(b => b.RoomId == room);
        if (includeCancelled != true)
            query = query.Where(b => b.CancelledAt == null);

        var result = await Project(query.OrderBy(b => b.Start)).ToListAsync(ct);
        return Results.Ok(result);
    }

    /// <summary>Taux d'occupation des salles actives sur les jours ouvrés de la période.</summary>
    private static async Task<IResult> GetOccupancyAsync(
        DateOnly? from, DateOnly? to, ReservoDbContext db, TimeProvider time, CancellationToken ct)
    {
        var (start, end, error) = ResolvePeriod(from, to, time);
        if (error is not null)
            return error;

        var rooms = await db.Rooms.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync(ct);

        var bookings = await db.Bookings.AsNoTracking()
            .Where(b => b.CancelledAt == null && b.Start >= start && b.Start < end)
            .Select(b => new { b.RoomId, b.Start, b.End })
            .ToListAsync(ct);

        var openHours = WorkingDays(start, end) * BookingRules.OpenHoursPerDay;
        var result = rooms.Select(room =>
        {
            var roomBookings = bookings.Where(b => b.RoomId == room.Id).ToList();
            var hours = roomBookings.Sum(b => (b.End - b.Start).TotalHours);
            var rate = openHours > 0 ? Math.Round(hours / openHours, 3) : 0;
            return new RoomOccupancyResponse(room.Id, room.Name, roomBookings.Count, hours, rate);
        })
        .OrderByDescending(r => r.OccupancyRate)
        .ToList();

        return Results.Ok(result);
    }

    private static IQueryable<BookingResponse> Project(IQueryable<Booking> query) =>
        query.Select(b => new BookingResponse(
            b.Id,
            b.RoomId,
            b.Room.Name,
            b.Room.Building.Name,
            b.Title,
            b.Start,
            b.End,
            b.Attendees,
            b.OwnerUsername,
            b.CancelledAt != null,
            b.CreatedAt));

    private static (DateTime Start, DateTime End, IResult? Error) ResolvePeriod(
        DateOnly? from, DateOnly? to, TimeProvider time)
    {
        var first = from ?? DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var last = to ?? first.AddDays(7);
        if (last <= first)
            return (default, default, Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["to"] = ["La fin de période doit être après son début."]
            }));
        if (last.DayNumber - first.DayNumber > 366)
            return (default, default, Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["to"] = ["La période est limitée à un an."]
            }));

        return (first.ToDateTime(TimeOnly.MinValue), last.ToDateTime(TimeOnly.MinValue), null);
    }

    private static int WorkingDays(DateTime start, DateTime end)
    {
        var count = 0;
        for (var day = start.Date; day < end.Date; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                count++;
        }
        return count;
    }
}
