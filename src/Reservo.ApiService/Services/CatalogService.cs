using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Reservo.ApiService.Common;
using Reservo.Contracts;
using Reservo.Persistence;

namespace Reservo.ApiService.Services;

/// <summary>Gestion des référentiels : bâtiments et équipements.</summary>
public sealed class CatalogService(
    ReservoDbContext db,
    IValidator<SaveBuildingRequest> buildingValidator,
    IValidator<SaveEquipmentRequest> equipmentValidator)
{
    public async Task<ServiceResult<BuildingResponse>> CreateBuildingAsync(SaveBuildingRequest request, CancellationToken ct)
    {
        var building = new Building();
        var error = await ApplyAsync(building, request, ct);
        if (error is not null)
            return error;

        db.Buildings.Add(building);
        await db.SaveChangesAsync(ct);
        return ToResponse(building);
    }

    public async Task<ServiceResult<BuildingResponse>> UpdateBuildingAsync(int id, SaveBuildingRequest request, CancellationToken ct)
    {
        var building = await db.Buildings.SingleOrDefaultAsync(b => b.Id == id, ct);
        if (building is null)
            return ServiceError.NotFound("Ce bâtiment n'existe pas.");

        var error = await ApplyAsync(building, request, ct);
        if (error is not null)
            return error;

        await db.SaveChangesAsync(ct);
        return ToResponse(building);
    }

    public async Task<ServiceResult<EquipmentResponse>> CreateEquipmentAsync(SaveEquipmentRequest request, CancellationToken ct)
    {
        var equipment = new Equipment();
        var error = await ApplyAsync(equipment, request, ct);
        if (error is not null)
            return error;

        db.Equipments.Add(equipment);
        await db.SaveChangesAsync(ct);
        return ToResponse(equipment);
    }

    public async Task<ServiceResult<EquipmentResponse>> UpdateEquipmentAsync(int id, SaveEquipmentRequest request, CancellationToken ct)
    {
        var equipment = await db.Equipments.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (equipment is null)
            return ServiceError.NotFound("Cet équipement n'existe pas.");

        var error = await ApplyAsync(equipment, request, ct);
        if (error is not null)
            return error;

        await db.SaveChangesAsync(ct);
        return ToResponse(equipment);
    }

    private async Task<ServiceError?> ApplyAsync(Building building, SaveBuildingRequest request, CancellationToken ct)
    {
        var validation = await buildingValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ServiceError.Validation(validation.ToDictionary());

        var name = request.Name.Trim();
        if (await db.Buildings.AnyAsync(b => b.Name == name && b.Id != building.Id, ct))
            return ServiceError.Validation(nameof(request.Name), "Un bâtiment porte déjà ce nom.");

        building.Name = name;
        building.Address = request.Address.Trim();
        return null;
    }

    private async Task<ServiceError?> ApplyAsync(Equipment equipment, SaveEquipmentRequest request, CancellationToken ct)
    {
        var validation = await equipmentValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ServiceError.Validation(validation.ToDictionary());

        var name = request.Name.Trim();
        if (await db.Equipments.AnyAsync(e => e.Name == name && e.Id != equipment.Id, ct))
            return ServiceError.Validation(nameof(request.Name), "Un équipement porte déjà ce nom.");

        equipment.Name = name;
        return null;
    }

    private static BuildingResponse ToResponse(Building building) => new(building.Id, building.Name, building.Address);

    private static EquipmentResponse ToResponse(Equipment equipment) => new(equipment.Id, equipment.Name);
}
