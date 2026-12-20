using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Reservo.Contracts;

namespace Reservo.ApiService.Tests;

public class ApiTests
{
    private static readonly DateTime Tuesday = ReservoApiFactory.Tuesday;

    private static async Task<int> RoomIdAsync(ReservoApiFactory factory, string name)
    {
        var rooms = await factory.Carla()
            .GetFromJsonAsync<List<RoomSummaryResponse>>("/api/rooms?includeInactive=true");
        return rooms!.Single(room => room.Name == name).Id;
    }

    private static CreateBookingRequest Booking(int roomId, int startHour, int endHour, int attendees = 2) => new()
    {
        RoomId = roomId,
        Title = "Réunion de test",
        Start = Tuesday.AddHours(startHour),
        End = Tuesday.AddHours(endHour),
        Attendees = attendees
    };

    // ---------- Accès public ----------

    [Fact]
    public async Task Le_catalogue_public_masque_les_salles_inactives()
    {
        await using var factory = new ReservoApiFactory();

        var rooms = await factory.Anonymous().GetFromJsonAsync<List<RoomSummaryResponse>>("/api/rooms");

        Assert.NotNull(rooms);
        Assert.Equal(5, rooms.Count);
        Assert.DoesNotContain(rooms, room => room.Name == "Salle Hamilton");
    }

    [Fact]
    public async Task Seul_un_gestionnaire_voit_les_salles_inactives()
    {
        await using var factory = new ReservoApiFactory();

        var forManager = await factory.Carla().GetFromJsonAsync<List<RoomSummaryResponse>>("/api/rooms?includeInactive=true");
        var forMember = await factory.Alice().GetFromJsonAsync<List<RoomSummaryResponse>>("/api/rooms?includeInactive=true");

        Assert.Equal(6, forManager!.Count);
        Assert.Equal(5, forMember!.Count);
    }

    [Fact]
    public async Task La_recherche_de_creneau_exclut_les_salles_occupees()
    {
        await using var factory = new ReservoApiFactory();

        // Salle Grace réservée mardi de 9h à 10h30, Salle Ada de 10h à 11h.
        var rooms = await factory.Anonymous().GetFromJsonAsync<List<RoomSummaryResponse>>(
            "/api/rooms?freeFrom=2026-12-08T09:30&freeTo=2026-12-08T10:00");

        Assert.DoesNotContain(rooms!, room => room.Name == "Salle Grace");
        Assert.Contains(rooms!, room => room.Name == "Salle Ada");
    }

    [Fact]
    public async Task Le_planning_public_ne_revele_pas_qui_a_reserve()
    {
        await using var factory = new ReservoApiFactory();
        var grace = await RoomIdAsync(factory, "Salle Grace");

        var response = await factory.Anonymous().GetAsync($"/api/rooms/{grace}/schedule?date=2026-12-08");
        var json = await response.Content.ReadAsStringAsync();
        var slots = JsonSerializer.Deserialize<List<ScheduleSlotResponse>>(json, JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, slots!.Count);
        Assert.DoesNotContain("bob", json);
        Assert.DoesNotContain("owner", json, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Réservations ----------

    [Fact]
    public async Task Reserver_sans_etre_connecte_renvoie_401()
    {
        await using var factory = new ReservoApiFactory();
        var ada = await RoomIdAsync(factory, "Salle Ada");

        var response = await factory.Anonymous().PostAsJsonAsync("/api/bookings", Booking(ada, 14, 15));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Un_membre_reserve_puis_retrouve_sa_reservation()
    {
        await using var factory = new ReservoApiFactory();
        var ada = await RoomIdAsync(factory, "Salle Ada");
        var alice = factory.Alice();

        var response = await alice.PostAsJsonAsync("/api/bookings", Booking(ada, 14, 15));
        var created = await response.Content.ReadFromJsonAsync<BookingResponse>();
        var mine = await alice.GetFromJsonAsync<List<BookingResponse>>("/api/bookings/mine");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("alice", created!.OwnerUsername);
        Assert.Contains(mine!, booking => booking.Id == created.Id);
    }

    [Fact]
    public async Task Un_creneau_qui_chevauche_une_reservation_renvoie_409()
    {
        await using var factory = new ReservoApiFactory();
        var grace = await RoomIdAsync(factory, "Salle Grace");

        // Déjà réservée de 9h à 10h30.
        var response = await factory.Alice().PostAsJsonAsync("/api/bookings", Booking(grace, 10, 11));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Depasser_la_capacite_de_la_salle_renvoie_400()
    {
        await using var factory = new ReservoApiFactory();
        var ada = await RoomIdAsync(factory, "Salle Ada"); // 4 places

        var response = await factory.Alice().PostAsJsonAsync("/api/bookings", Booking(ada, 16, 17, attendees: 5));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = problem.GetProperty("errors").EnumerateObject().Select(p => p.Name);
        Assert.Contains(errors, name => name.Equals("Attendees", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Une_salle_inactive_n_est_pas_reservable()
    {
        await using var factory = new ReservoApiFactory();
        var hamilton = await RoomIdAsync(factory, "Salle Hamilton");

        var response = await factory.Alice().PostAsJsonAsync("/api/bookings", Booking(hamilton, 9, 10));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Seul_l_auteur_ou_un_gestionnaire_peut_annuler()
    {
        await using var factory = new ReservoApiFactory();
        var ada = await RoomIdAsync(factory, "Salle Ada");
        var alice = factory.Alice();
        var created = await (await alice.PostAsJsonAsync("/api/bookings", Booking(ada, 14, 15)))
            .Content.ReadFromJsonAsync<BookingResponse>();

        var byBob = await factory.Bob().DeleteAsync($"/api/bookings/{created!.Id}");
        var byCarla = await factory.Carla().DeleteAsync($"/api/bookings/{created.Id}");
        var mine = await alice.GetFromJsonAsync<List<BookingResponse>>("/api/bookings/mine");

        Assert.Equal(HttpStatusCode.Forbidden, byBob.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byCarla.StatusCode);
        Assert.True(mine!.Single(b => b.Id == created.Id).IsCancelled);
    }

    [Fact]
    public async Task Un_creneau_annule_peut_etre_reserve_de_nouveau()
    {
        await using var factory = new ReservoApiFactory();
        var ada = await RoomIdAsync(factory, "Salle Ada");
        var alice = factory.Alice();
        var first = await (await alice.PostAsJsonAsync("/api/bookings", Booking(ada, 14, 15)))
            .Content.ReadFromJsonAsync<BookingResponse>();

        await alice.DeleteAsync($"/api/bookings/{first!.Id}");
        var again = await factory.Bob().PostAsJsonAsync("/api/bookings", Booking(ada, 14, 15));

        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    // ---------- Gestion ----------

    [Fact]
    public async Task La_liste_globale_et_les_statistiques_sont_reservees_au_gestionnaire()
    {
        await using var factory = new ReservoApiFactory();

        var byMember = await factory.Alice().GetAsync("/api/bookings");
        var statsByMember = await factory.Alice().GetAsync("/api/stats/occupancy");
        var all = await factory.Carla().GetFromJsonAsync<List<BookingResponse>>("/api/bookings");
        var stats = await factory.Carla().GetFromJsonAsync<List<RoomOccupancyResponse>>("/api/stats/occupancy");

        Assert.Equal(HttpStatusCode.Forbidden, byMember.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, statsByMember.StatusCode);
        Assert.Equal(6, all!.Count);
        Assert.Equal(5, stats!.Count);
        Assert.All(stats, room => Assert.InRange(room.OccupancyRate, 0, 1));
    }

    [Fact]
    public async Task Seul_un_gestionnaire_cree_une_salle()
    {
        await using var factory = new ReservoApiFactory();
        var buildings = await factory.Anonymous().GetFromJsonAsync<List<BuildingResponse>>("/api/buildings");
        var request = new SaveRoomRequest
        {
            Name = "Salle Knuth",
            Description = "Nouvelle salle",
            Capacity = 8,
            BuildingId = buildings![0].Id,
            IsActive = true
        };

        var byMember = await factory.Alice().PostAsJsonAsync("/api/rooms", request);
        var byManager = await factory.Carla().PostAsJsonAsync("/api/rooms", request);
        var duplicate = await factory.Carla().PostAsJsonAsync("/api/rooms", request);

        Assert.Equal(HttpStatusCode.Forbidden, byMember.StatusCode);
        Assert.Equal(HttpStatusCode.Created, byManager.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }
}
