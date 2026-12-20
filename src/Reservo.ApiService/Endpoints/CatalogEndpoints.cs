using Microsoft.EntityFrameworkCore;
using Reservo.ApiService.Common;
using Reservo.ApiService.Services;
using Reservo.Contracts;
using Reservo.Persistence;

namespace Reservo.ApiService.Endpoints;

/// <summary>Référentiels : bâtiments et équipements. Lecture publique, écriture réservée au gestionnaire.</summary>
public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var buildings = app.MapGroup("/api/buildings").WithTags("Catalogue");
        buildings.MapGet("", GetBuildingsAsync);
        buildings.MapPost("", CreateBuildingAsync).RequireAuthorization(AppPolicies.Manager);
        buildings.MapPut("/{id:int}", UpdateBuildingAsync).RequireAuthorization(AppPolicies.Manager);

        var equipments = app.MapGroup("/api/equipments").WithTags("Catalogue");
        equipments.MapGet("", GetEquipmentsAsync);
        equipments.MapPost("", CreateEquipmentAsync).RequireAuthorization(AppPolicies.Manager);
        equipments.MapPut("/{id:int}", UpdateEquipmentAsync).RequireAuthorization(AppPolicies.Manager);

        return app;
    }

    private static async Task<List<BuildingResponse>> GetBuildingsAsync(ReservoDbContext db, CancellationToken ct) =>
        await db.Buildings.AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BuildingResponse(b.Id, b.Name, b.Address))
            .ToListAsync(ct);

    private static async Task<List<EquipmentResponse>> GetEquipmentsAsync(ReservoDbContext db, CancellationToken ct) =>
        await db.Equipments.AsNoTracking()
            .OrderBy(e => e.Name)
            .Select(e => new EquipmentResponse(e.Id, e.Name))
            .ToListAsync(ct);

    private static async Task<IResult> CreateBuildingAsync(SaveBuildingRequest request, CatalogService catalog, CancellationToken ct)
    {
        var result = await catalog.CreateBuildingAsync(request, ct);
        return result.IsSuccess
            ? Results.Created($"/api/buildings/{result.Value.Id}", result.Value)
            : result.Error.ToProblem();
    }

    private static async Task<IResult> UpdateBuildingAsync(int id, SaveBuildingRequest request, CatalogService catalog, CancellationToken ct)
    {
        var result = await catalog.UpdateBuildingAsync(id, request, ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<IResult> CreateEquipmentAsync(SaveEquipmentRequest request, CatalogService catalog, CancellationToken ct)
    {
        var result = await catalog.CreateEquipmentAsync(request, ct);
        return result.IsSuccess
            ? Results.Created($"/api/equipments/{result.Value.Id}", result.Value)
            : result.Error.ToProblem();
    }

    private static async Task<IResult> UpdateEquipmentAsync(int id, SaveEquipmentRequest request, CatalogService catalog, CancellationToken ct)
    {
        var result = await catalog.UpdateEquipmentAsync(id, request, ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }
}
