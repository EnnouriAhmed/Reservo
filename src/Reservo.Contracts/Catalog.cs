namespace Reservo.Contracts;

/// <summary>Création ou modification d'un bâtiment (gestionnaire).</summary>
public sealed class SaveBuildingRequest
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
}

/// <summary>Création ou modification d'un équipement (gestionnaire).</summary>
public sealed class SaveEquipmentRequest
{
    public string Name { get; set; } = "";
}
