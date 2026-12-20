using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Reservo.ApiService.Common;
using Reservo.Contracts;
using Reservo.Persistence;

namespace Reservo.ApiService.Services;

public sealed class RoomService(ReservoDbContext db, IValidator<SaveRoomRequest> validator)
{
    public async Task<ServiceResult<RoomDetailResponse>> CreateAsync(SaveRoomRequest request, CancellationToken ct)
    {
        var room = new Room();
        var error = await ApplyAsync(room, request, ct);
        if (error is not null)
            return error;

        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);
        return ToDetail(room);
    }

    public async Task<ServiceResult<RoomDetailResponse>> UpdateAsync(int id, SaveRoomRequest request, CancellationToken ct)
    {
        var room = await db.Rooms
            .Include(r => r.Equipments)
            .SingleOrDefaultAsync(r => r.Id == id, ct);
        if (room is null)
            return ServiceError.NotFound("Cette salle n'existe pas.");

        var error = await ApplyAsync(room, request, ct);
        if (error is not null)
            return error;

        await db.SaveChangesAsync(ct);
        return ToDetail(room);
    }

    private async Task<ServiceError?> ApplyAsync(Room room, SaveRoomRequest request, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ServiceError.Validation(validation.ToDictionary());

        var building = await db.Buildings.SingleOrDefaultAsync(b => b.Id == request.BuildingId, ct);
        if (building is null)
            return ServiceError.Validation(nameof(request.BuildingId), "Ce bâtiment n'existe pas.");

        var name = request.Name.Trim();
        var duplicate = await db.Rooms.AnyAsync(r =>
            r.BuildingId == building.Id && r.Name == name && r.Id != room.Id, ct);
        if (duplicate)
            return ServiceError.Validation(nameof(request.Name), "Une salle porte déjà ce nom dans ce bâtiment.");

        var equipments = await db.Equipments
            .Where(e => request.EquipmentIds.Contains(e.Id))
            .ToListAsync(ct);
        if (equipments.Count != request.EquipmentIds.Count)
            return ServiceError.Validation(nameof(request.EquipmentIds), "Un équipement sélectionné n'existe pas.");

        room.Name = name;
        room.Description = request.Description.Trim();
        room.Capacity = request.Capacity;
        room.IsActive = request.IsActive;
        room.Building = building;
        room.Equipments.Clear();
        room.Equipments.AddRange(equipments);
        return null;
    }

    private static RoomDetailResponse ToDetail(Room room) => new(
        room.Id,
        room.Name,
        room.Description,
        room.Capacity,
        room.IsActive,
        new BuildingResponse(room.Building.Id, room.Building.Name, room.Building.Address),
        room.Equipments
            .OrderBy(e => e.Name)
            .Select(e => new EquipmentResponse(e.Id, e.Name))
            .ToList());
}
