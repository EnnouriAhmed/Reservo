using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Reservo.ApiService.Common;
using Reservo.ApiService.Services;
using Reservo.Contracts;
using Reservo.Persistence;

namespace Reservo.ApiService.Endpoints;

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/api/rooms").WithTags("Salles");

        // Public
        rooms.MapGet("", SearchAsync);
        rooms.MapGet("/{id:int}", GetByIdAsync);
        rooms.MapGet("/{id:int}/schedule", GetScheduleAsync);

        // Gestionnaire
        rooms.MapPost("", CreateAsync).RequireAuthorization(AppPolicies.Manager);
        rooms.MapPut("/{id:int}", UpdateAsync).RequireAuthorization(AppPolicies.Manager);

        return app;
    }

    /// <summary>
    /// Catalogue filtrable. <paramref name="freeFrom"/> et <paramref name="freeTo"/>
    /// ne gardent que les salles libres sur tout le créneau. Les salles inactives
    /// ne sont visibles que d'un gestionnaire qui les demande explicitement.
    /// </summary>
    private static async Task<IResult> SearchAsync(
        int? buildingId,
        int? minCapacity,
        int? equipmentId,
        DateTime? freeFrom,
        DateTime? freeTo,
        bool? includeInactive,
        ClaimsPrincipal user,
        ReservoDbContext db,
        CancellationToken ct)
    {
        IQueryable<Room> query = db.Rooms.AsNoTracking();

        if (includeInactive != true || !user.IsManager())
            query = query.Where(r => r.IsActive);
        if (buildingId is int building)
            query = query.Where(r => r.BuildingId == building);
        if (minCapacity is int capacity)
            query = query.Where(r => r.Capacity >= capacity);
        if (equipmentId is int equipment)
            query = query.Where(r => r.Equipments.Any(e => e.Id == equipment));

        if (freeFrom.HasValue != freeTo.HasValue)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["freeFrom"] = ["Indiquez le début et la fin du créneau recherché."]
            });
        if (freeFrom is DateTime from && freeTo is DateTime to)
        {
            if (to <= from)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["freeTo"] = ["La fin du créneau doit être après son début."]
                });

            query = query.Where(r => !r.Bookings.Any(b =>
                b.CancelledAt == null && b.Start < to && from < b.End));
        }

        var result = await query
            .OrderBy(r => r.Building.Name).ThenBy(r => r.Name)
            .Select(r => new RoomSummaryResponse(
                r.Id,
                r.Name,
                r.Capacity,
                r.IsActive,
                r.BuildingId,
                r.Building.Name,
                r.Equipments.OrderBy(e => e.Name).Select(e => e.Name).ToList()))
            .ToListAsync(ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> GetByIdAsync(int id, ReservoDbContext db, CancellationToken ct)
    {
        var room = await db.Rooms.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoomDetailResponse(
                r.Id,
                r.Name,
                r.Description,
                r.Capacity,
                r.IsActive,
                new BuildingResponse(r.Building.Id, r.Building.Name, r.Building.Address),
                r.Equipments.OrderBy(e => e.Name).Select(e => new EquipmentResponse(e.Id, e.Name)).ToList()))
            .SingleOrDefaultAsync(ct);

        return room is null ? Results.NotFound() : Results.Ok(room);
    }

    /// <summary>Créneaux occupés d'une journée, sans information personnelle.</summary>
    private static async Task<IResult> GetScheduleAsync(
        int id, DateOnly date, ReservoDbContext db, CancellationToken ct)
    {
        if (!await db.Rooms.AnyAsync(r => r.Id == id, ct))
            return Results.NotFound();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var slots = await db.Bookings.AsNoTracking()
            .Where(b => b.RoomId == id && b.CancelledAt == null && b.Start < dayEnd && dayStart < b.End)
            .OrderBy(b => b.Start)
            .Select(b => new ScheduleSlotResponse(b.Start, b.End))
            .ToListAsync(ct);

        return Results.Ok(slots);
    }

    private static async Task<IResult> CreateAsync(SaveRoomRequest request, RoomService rooms, CancellationToken ct)
    {
        var result = await rooms.CreateAsync(request, ct);
        return result.IsSuccess
            ? Results.Created($"/api/rooms/{result.Value.Id}", result.Value)
            : result.Error.ToProblem();
    }

    private static async Task<IResult> UpdateAsync(int id, SaveRoomRequest request, RoomService rooms, CancellationToken ct)
    {
        var result = await rooms.UpdateAsync(id, request, ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }
}
