using Microsoft.EntityFrameworkCore;

namespace Reservo.Persistence;

/// <summary>Jeu de données de démonstration, inséré seulement si la base est vide.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(ReservoDbContext db, DateTime today, CancellationToken ct = default)
    {
        if (await db.Buildings.AnyAsync(ct))
            return;

        var projector = new Equipment { Name = "Vidéoprojecteur" };
        var screen = new Equipment { Name = "Écran TV" };
        var visio = new Equipment { Name = "Visioconférence" };
        var whiteboard = new Equipment { Name = "Tableau blanc" };
        var paperboard = new Equipment { Name = "Paperboard" };
        var accessible = new Equipment { Name = "Accès PMR" };

        var atlas = new Building { Name = "Bâtiment Atlas", Address = "12 rue des Lilas, 69003 Lyon" };
        var boreal = new Building { Name = "Bâtiment Boréal", Address = "4 place Bellecour, 69002 Lyon" };

        var rooms = new List<Room>
        {
            new()
            {
                Name = "Salle Ada", Building = atlas, Capacity = 4,
                Description = "Petite salle calme, idéale pour un point d'équipe ou un entretien.",
                Equipments = [screen, whiteboard]
            },
            new()
            {
                Name = "Salle Grace", Building = atlas, Capacity = 10,
                Description = "Salle de réunion lumineuse avec équipement de visioconférence.",
                Equipments = [projector, visio, whiteboard, accessible]
            },
            new()
            {
                Name = "Auditorium Turing", Building = atlas, Capacity = 80,
                Description = "Grand amphithéâtre pour les présentations et formations.",
                Equipments = [projector, visio, accessible]
            },
            new()
            {
                Name = "Atelier Lovelace", Building = boreal, Capacity = 16,
                Description = "Espace modulable pour ateliers créatifs, tables mobiles.",
                Equipments = [paperboard, whiteboard, screen]
            },
            new()
            {
                Name = "Box Hopper", Building = boreal, Capacity = 2,
                Description = "Cabine insonorisée pour appels et visios individuelles.",
                Equipments = [visio]
            },
            new()
            {
                Name = "Salle Hamilton", Building = boreal, Capacity = 12, IsActive = false,
                Description = "En travaux jusqu'à nouvel ordre.",
                Equipments = [projector, accessible]
            }
        };

        db.Rooms.AddRange(rooms);

        // Quelques réservations sur les prochains jours ouvrés.
        var day1 = NextWorkingDay(today);
        var day2 = NextWorkingDay(day1);
        db.Bookings.AddRange(
            NewBooking(rooms[1], "Comité de pilotage", day1.AddHours(9), day1.AddHours(10.5), 8, "bob", today),
            NewBooking(rooms[1], "Point client Dupont", day1.AddHours(14), day1.AddHours(15), 5, "alice", today),
            NewBooking(rooms[0], "Entretien annuel", day1.AddHours(10), day1.AddHours(11), 2, "carla", today),
            NewBooking(rooms[2], "Formation sécurité", day2.AddHours(9), day2.AddHours(12), 45, "carla", today),
            NewBooking(rooms[3], "Atelier design sprint", day2.AddHours(13.5), day2.AddHours(17), 12, "alice", today),
            NewBooking(rooms[4], "Visio recrutement", day2.AddHours(11), day2.AddHours(11.5), 1, "bob", today));

        await db.SaveChangesAsync(ct);
    }

    private static Booking NewBooking(
        Room room, string title, DateTime start, DateTime end, int attendees, string owner, DateTime today) => new()
    {
        Room = room,
        Title = title,
        Start = start,
        End = end,
        Attendees = attendees,
        OwnerUsername = owner,
        CreatedAt = today
    };

    private static DateTime NextWorkingDay(DateTime date)
    {
        var next = date.Date.AddDays(1);
        while (next.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            next = next.AddDays(1);
        return next;
    }
}
