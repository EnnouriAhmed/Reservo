using System.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Reservo.ApiService.Common;
using Reservo.Contracts;
using Reservo.Persistence;

namespace Reservo.ApiService.Services;

public sealed class BookingService(
    ReservoDbContext db,
    IValidator<CreateBookingRequest> validator,
    TimeProvider time)
{
    private DateTime Now => time.GetLocalNow().DateTime;

    public async Task<ServiceResult<BookingResponse>> CreateAsync(
        CreateBookingRequest request, string owner, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return ServiceError.Validation(validation.ToDictionary());

        // Sérialisable : deux demandes simultanées sur le même créneau ne peuvent
        // pas passer toutes les deux la vérification de chevauchement.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var room = await db.Rooms
            .Include(r => r.Building)
            .SingleOrDefaultAsync(r => r.Id == request.RoomId, ct);
        if (room is null)
            return ServiceError.NotFound("Cette salle n'existe pas.");
        if (!room.IsActive)
            return ServiceError.Validation(nameof(request.RoomId), "Cette salle n'est pas réservable actuellement.");
        if (request.Attendees > room.Capacity)
            return ServiceError.Validation(nameof(request.Attendees),
                $"{room.Name} accueille au plus {room.Capacity} personne(s).");

        var overlaps = await db.Bookings.AnyAsync(b =>
            b.RoomId == room.Id
            && b.CancelledAt == null
            && b.Start < request.End
            && request.Start < b.End, ct);
        if (overlaps)
            return ServiceError.Conflict("Ce créneau chevauche une réservation existante pour cette salle.");

        var booking = new Booking
        {
            RoomId = room.Id,
            Title = request.Title.Trim(),
            Start = request.Start,
            End = request.End,
            Attendees = request.Attendees,
            OwnerUsername = owner,
            CreatedAt = Now
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return ToResponse(booking, room);
    }

    /// <summary>
    /// Annulation logique : la réservation reste visible dans l'historique.
    /// Seul son auteur ou un gestionnaire peut l'annuler.
    /// </summary>
    public async Task<ServiceResult<bool>> CancelAsync(
        int bookingId, string username, bool isManager, CancellationToken ct)
    {
        var booking = await db.Bookings.SingleOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null)
            return ServiceError.NotFound("Cette réservation n'existe pas.");
        if (booking.OwnerUsername != username && !isManager)
            return ServiceError.Forbidden("Vous ne pouvez annuler que vos propres réservations.");
        if (booking.CancelledAt is not null)
            return true; // Idempotent : déjà annulée.
        if (booking.End <= Now)
            return ServiceError.Conflict("Une réservation terminée ne peut plus être annulée.");

        booking.CancelledAt = Now;
        booking.CancelledBy = username;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public static BookingResponse ToResponse(Booking booking, Room room) => new(
        booking.Id,
        room.Id,
        room.Name,
        room.Building.Name,
        booking.Title,
        booking.Start,
        booking.End,
        booking.Attendees,
        booking.OwnerUsername,
        booking.CancelledAt is not null,
        booking.CreatedAt);
}
