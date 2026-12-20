using System.Net;
using System.Net.Http.Json;
using Reservo.Contracts;

namespace Reservo.ApiService.Tests;

public class CatalogApiTests
{
    private static readonly SaveBuildingRequest NewBuilding = new()
    {
        Name = "Bâtiment Cèdre",
        Address = "1 rue de Paris, 59000 Lille"
    };

    [Fact]
    public async Task Seul_un_gestionnaire_cree_un_batiment()
    {
        await using var factory = new ReservoApiFactory();

        var anonymous = await factory.Anonymous().PostAsJsonAsync("/api/buildings", NewBuilding);
        var byMember = await factory.Alice().PostAsJsonAsync("/api/buildings", NewBuilding);
        var byManager = await factory.Carla().PostAsJsonAsync("/api/buildings", NewBuilding);
        var buildings = await factory.Anonymous().GetFromJsonAsync<List<BuildingResponse>>("/api/buildings");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byMember.StatusCode);
        Assert.Equal(HttpStatusCode.Created, byManager.StatusCode);
        Assert.Contains(buildings!, building => building.Name == "Bâtiment Cèdre");
    }

    [Fact]
    public async Task Un_nom_de_batiment_deja_pris_est_refuse()
    {
        await using var factory = new ReservoApiFactory();

        var duplicate = await factory.Carla().PostAsJsonAsync("/api/buildings",
            new SaveBuildingRequest { Name = "Bâtiment Atlas", Address = "Ailleurs" });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task Un_gestionnaire_renomme_un_equipement()
    {
        await using var factory = new ReservoApiFactory();
        var equipments = await factory.Anonymous().GetFromJsonAsync<List<EquipmentResponse>>("/api/equipments");
        var paperboard = equipments!.Single(e => e.Name == "Paperboard");

        var byMember = await factory.Alice().PutAsJsonAsync($"/api/equipments/{paperboard.Id}",
            new SaveEquipmentRequest { Name = "Tableau papier" });
        var byManager = await factory.Carla().PutAsJsonAsync($"/api/equipments/{paperboard.Id}",
            new SaveEquipmentRequest { Name = "Tableau papier" });
        var missing = await factory.Carla().PutAsJsonAsync("/api/equipments/9999",
            new SaveEquipmentRequest { Name = "Inconnu" });
        var after = await factory.Anonymous().GetFromJsonAsync<List<EquipmentResponse>>("/api/equipments");

        Assert.Equal(HttpStatusCode.Forbidden, byMember.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byManager.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Contains(after!, e => e.Id == paperboard.Id && e.Name == "Tableau papier");
    }

    [Fact]
    public async Task Sans_jeu_de_demo_la_base_demarre_vide_et_le_gestionnaire_la_remplit()
    {
        await using var factory = new ReservoApiFactory(demoData: false);
        var carla = factory.Carla();

        Assert.Empty((await factory.Anonymous().GetFromJsonAsync<List<BuildingResponse>>("/api/buildings"))!);
        Assert.Empty((await factory.Anonymous().GetFromJsonAsync<List<EquipmentResponse>>("/api/equipments"))!);
        Assert.Empty((await factory.Anonymous().GetFromJsonAsync<List<RoomSummaryResponse>>("/api/rooms"))!);

        var building = await (await carla.PostAsJsonAsync("/api/buildings", NewBuilding))
            .Content.ReadFromJsonAsync<BuildingResponse>();
        var equipment = await (await carla.PostAsJsonAsync("/api/equipments", new SaveEquipmentRequest { Name = "Visioconférence" }))
            .Content.ReadFromJsonAsync<EquipmentResponse>();
        var room = await carla.PostAsJsonAsync("/api/rooms", new SaveRoomRequest
        {
            Name = "Salle Knuth",
            Description = "Première salle",
            Capacity = 8,
            BuildingId = building!.Id,
            IsActive = true,
            EquipmentIds = [equipment!.Id]
        });
        var rooms = await factory.Anonymous().GetFromJsonAsync<List<RoomSummaryResponse>>("/api/rooms");

        Assert.Equal(HttpStatusCode.Created, room.StatusCode);
        var created = Assert.Single(rooms!);
        Assert.Equal("Salle Knuth", created.Name);
        Assert.Equal(new[] { "Visioconférence" }, created.Equipments);
    }
}
