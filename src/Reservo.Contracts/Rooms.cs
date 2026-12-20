namespace Reservo.Contracts;

public sealed record BuildingResponse(int Id, string Name, string Address);

public sealed record EquipmentResponse(int Id, string Name);

public sealed record RoomSummaryResponse(
    int Id,
    string Name,
    int Capacity,
    bool IsActive,
    int BuildingId,
    string BuildingName,
    IReadOnlyList<string> Equipments);

public sealed record RoomDetailResponse(
    int Id,
    string Name,
    string Description,
    int Capacity,
    bool IsActive,
    BuildingResponse Building,
    IReadOnlyList<EquipmentResponse> Equipments);

/// <summary>
/// Créneau occupé d'une salle. Volontairement anonyme : le planning est public,
/// l'identité de la personne qui réserve ne l'est pas.
/// </summary>
public sealed record ScheduleSlotResponse(DateTime Start, DateTime End);

/// <summary>Création ou modification d'une salle (gestionnaire).</summary>
public sealed class SaveRoomRequest
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacity { get; set; } = 4;
    public int BuildingId { get; set; }
    public bool IsActive { get; set; } = true;
    public List<int> EquipmentIds { get; set; } = [];
}

/// <summary>Filtres de recherche du catalogue (tous optionnels).</summary>
public sealed record RoomSearch(
    int? BuildingId = null,
    int? MinCapacity = null,
    int? EquipmentId = null,
    DateTime? FreeFrom = null,
    DateTime? FreeTo = null);
