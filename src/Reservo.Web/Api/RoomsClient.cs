using System.Globalization;
using Reservo.Contracts;

namespace Reservo.Web.Api;

public sealed class RoomsClient(HttpClient http, IHttpContextAccessor contexts)
    : ApiClientBase(http, contexts)
{
    public Task<List<BuildingResponse>> GetBuildingsAsync(CancellationToken ct) =>
        GetAsync<List<BuildingResponse>>("/api/buildings", authenticated: false, ct);

    public Task<List<EquipmentResponse>> GetEquipmentsAsync(CancellationToken ct) =>
        GetAsync<List<EquipmentResponse>>("/api/equipments", authenticated: false, ct);

    /// <param name="includeInactive">Réservé aux gestionnaires : le jeton est alors envoyé.</param>
    public Task<List<RoomSummaryResponse>> SearchAsync(RoomSearch search, CancellationToken ct, bool includeInactive = false)
    {
        var query = new List<string>();
        if (search.BuildingId is int building) query.Add($"buildingId={building}");
        if (search.MinCapacity is int capacity) query.Add($"minCapacity={capacity}");
        if (search.EquipmentId is int equipment) query.Add($"equipmentId={equipment}");
        if (search.FreeFrom is DateTime from) query.Add($"freeFrom={Format(from)}");
        if (search.FreeTo is DateTime to) query.Add($"freeTo={Format(to)}");
        if (includeInactive) query.Add("includeInactive=true");

        var uri = query.Count == 0 ? "/api/rooms" : $"/api/rooms?{string.Join('&', query)}";
        return GetAsync<List<RoomSummaryResponse>>(uri, authenticated: includeInactive, ct);
    }

    public Task<RoomDetailResponse?> GetRoomAsync(int id, CancellationToken ct) =>
        FindAsync<RoomDetailResponse>($"/api/rooms/{id}", ct);

    public Task<List<ScheduleSlotResponse>> GetScheduleAsync(int roomId, DateOnly date, CancellationToken ct) =>
        GetAsync<List<ScheduleSlotResponse>>(
            $"/api/rooms/{roomId}/schedule?date={date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}",
            authenticated: false, ct);

    public Task<ApiResult<RoomDetailResponse>> CreateAsync(SaveRoomRequest request, CancellationToken ct) =>
        SendAsync<RoomDetailResponse>(HttpMethod.Post, "/api/rooms", request, ct);

    public Task<ApiResult<RoomDetailResponse>> UpdateAsync(int id, SaveRoomRequest request, CancellationToken ct) =>
        SendAsync<RoomDetailResponse>(HttpMethod.Put, $"/api/rooms/{id}", request, ct);

    public Task<ApiResult<BuildingResponse>> CreateBuildingAsync(SaveBuildingRequest request, CancellationToken ct) =>
        SendAsync<BuildingResponse>(HttpMethod.Post, "/api/buildings", request, ct);

    public Task<ApiResult<BuildingResponse>> UpdateBuildingAsync(int id, SaveBuildingRequest request, CancellationToken ct) =>
        SendAsync<BuildingResponse>(HttpMethod.Put, $"/api/buildings/{id}", request, ct);

    public Task<ApiResult<EquipmentResponse>> CreateEquipmentAsync(SaveEquipmentRequest request, CancellationToken ct) =>
        SendAsync<EquipmentResponse>(HttpMethod.Post, "/api/equipments", request, ct);

    public Task<ApiResult<EquipmentResponse>> UpdateEquipmentAsync(int id, SaveEquipmentRequest request, CancellationToken ct) =>
        SendAsync<EquipmentResponse>(HttpMethod.Put, $"/api/equipments/{id}", request, ct);

    private static string Format(DateTime value) =>
        Uri.EscapeDataString(value.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture));
}
