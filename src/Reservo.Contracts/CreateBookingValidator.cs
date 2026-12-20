using FluentValidation;

namespace Reservo.Contracts;

/// <summary>
/// Règles indépendantes de la base de données. La capacité de la salle et les
/// chevauchements sont vérifiés côté API, qui seule connaît l'état réel.
/// </summary>
public sealed class CreateBookingValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingValidator(TimeProvider time)
    {
        RuleFor(request => request.RoomId)
            .GreaterThan(0).WithMessage("La salle est obligatoire.");

        RuleFor(request => request.Title)
            .Cascade(CascadeMode.Stop)
            .Must(title => !string.IsNullOrWhiteSpace(title))
                .WithMessage("L'objet de la réunion est obligatoire.")
            .MaximumLength(100).WithMessage("L'objet est limité à 100 caractères.");

        RuleFor(request => request.Attendees)
            .InclusiveBetween(1, 500).WithMessage("Le nombre de participants doit être entre 1 et 500.");

        RuleFor(request => request.Start)
            .Cascade(CascadeMode.Stop)
            .Must(start => start > Now(time))
                .WithMessage("Le début doit être dans le futur.")
            .Must(start => start.Date <= Now(time).Date.AddDays(BookingRules.MaxDaysInAdvance))
                .WithMessage($"On ne peut pas réserver plus de {BookingRules.MaxDaysInAdvance} jours à l'avance.")
            .Must(IsOnSlot)
                .WithMessage($"Le début doit tomber sur un quart d'heure (ex. 9h00, 9h15).")
            .Must(start => TimeOnly.FromDateTime(start) >= BookingRules.OpeningTime)
                .WithMessage($"Le site ouvre à {BookingRules.OpeningTime:HH\\hmm}.");

        RuleFor(request => request.End)
            .Cascade(CascadeMode.Stop)
            .Must((request, end) => end > request.Start)
                .WithMessage("La fin doit être après le début.")
            .Must((request, end) => end.Date == request.Start.Date)
                .WithMessage("La réservation doit tenir sur une seule journée.")
            .Must(IsOnSlot)
                .WithMessage("La fin doit tomber sur un quart d'heure (ex. 10h00, 10h15).")
            .Must(end => TimeOnly.FromDateTime(end) <= BookingRules.ClosingTime)
                .WithMessage($"Le site ferme à {BookingRules.ClosingTime:HH\\hmm}.")
            .Must((request, end) => end - request.Start >= BookingRules.MinDuration)
                .WithMessage("La durée minimale est de 15 minutes.")
            .Must((request, end) => end - request.Start <= BookingRules.MaxDuration)
                .WithMessage("La durée maximale est de 8 heures.");
    }

    private static DateTime Now(TimeProvider time) => time.GetLocalNow().DateTime;

    private static bool IsOnSlot(DateTime value) =>
        value.Minute % BookingRules.SlotMinutes == 0 && value.Second == 0 && value.Millisecond == 0;
}
