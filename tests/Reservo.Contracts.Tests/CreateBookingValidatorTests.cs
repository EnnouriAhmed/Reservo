using FluentValidation.TestHelper;

namespace Reservo.Contracts.Tests;

public class CreateBookingValidatorTests
{
    // Lundi 7 décembre 2026, 8h00.
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0);
    private readonly CreateBookingValidator validator = new(new FixedTimeProvider(new DateTimeOffset(Now, TimeSpan.Zero)));

    private static CreateBookingRequest Valid() => new()
    {
        RoomId = 1,
        Title = "Point d'équipe",
        Start = Now.Date.AddDays(1).AddHours(10),
        End = Now.Date.AddDays(1).AddHours(11),
        Attendees = 4
    };

    [Fact]
    public void Une_demande_correcte_est_acceptee()
    {
        validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_objet_vide_est_refuse(string title)
    {
        var request = Valid();
        request.Title = title;

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.Title)
            .WithErrorMessage("L'objet de la réunion est obligatoire.");
    }

    [Fact]
    public void Un_objet_de_plus_de_100_caracteres_est_refuse()
    {
        var request = Valid();
        request.Title = new string('a', 101);

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Title);
    }

    [Fact]
    public void Un_debut_dans_le_passe_est_refuse()
    {
        var request = Valid();
        request.Start = Now.AddHours(-1);
        request.End = Now.AddHours(1);

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.Start)
            .WithErrorMessage("Le début doit être dans le futur.");
    }

    [Fact]
    public void Une_fin_avant_le_debut_est_refusee()
    {
        var request = Valid();
        request.End = request.Start.AddMinutes(-15);

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.End)
            .WithErrorMessage("La fin doit être après le début.");
    }

    [Fact]
    public void Un_horaire_hors_quart_d_heure_est_refuse()
    {
        var request = Valid();
        request.Start = request.Start.AddMinutes(10);

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Start);
    }

    [Fact]
    public void Un_debut_avant_l_ouverture_est_refuse()
    {
        var request = Valid();
        request.Start = request.Start.Date.AddHours(6).AddMinutes(45);

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Start);
    }

    [Fact]
    public void Une_fin_apres_la_fermeture_est_refusee()
    {
        var request = Valid();
        request.Start = request.Start.Date.AddHours(20);
        request.End = request.Start.Date.AddHours(21).AddMinutes(15);

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.End);
    }

    [Fact]
    public void Une_reservation_sur_deux_jours_est_refusee()
    {
        var request = Valid();
        request.End = request.Start.AddDays(1);

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.End)
            .WithErrorMessage("La réservation doit tenir sur une seule journée.");
    }

    [Fact]
    public void Une_duree_de_plus_de_8_heures_est_refusee()
    {
        var request = Valid();
        request.Start = request.Start.Date.AddHours(8);
        request.End = request.Start.AddHours(8).AddMinutes(15);

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.End)
            .WithErrorMessage("La durée maximale est de 8 heures.");
    }

    [Fact]
    public void Une_reservation_a_plus_de_90_jours_est_refusee()
    {
        var request = Valid();
        request.Start = Now.Date.AddDays(91).AddHours(10);
        request.End = request.Start.AddHours(1);

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Start);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public void Un_nombre_de_participants_hors_limites_est_refuse(int attendees)
    {
        var request = Valid();
        request.Attendees = attendees;

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Attendees);
    }
}
