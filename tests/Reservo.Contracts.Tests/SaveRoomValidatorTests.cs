using FluentValidation.TestHelper;

namespace Reservo.Contracts.Tests;

public class SaveRoomValidatorTests
{
    private readonly SaveRoomValidator validator = new();

    private static SaveRoomRequest Valid() => new()
    {
        Name = "Salle Ada",
        Description = "Petite salle calme.",
        Capacity = 6,
        BuildingId = 1,
        IsActive = true,
        EquipmentIds = [1, 2]
    };

    [Fact]
    public void Une_salle_correcte_est_acceptee()
    {
        validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Un_nom_vide_est_refuse()
    {
        var request = Valid();
        request.Name = " ";

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.Name)
            .WithErrorMessage("Le nom est obligatoire.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public void Une_capacite_hors_limites_est_refusee(int capacity)
    {
        var request = Valid();
        request.Capacity = capacity;

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Capacity);
    }

    [Fact]
    public void Le_batiment_est_obligatoire()
    {
        var request = Valid();
        request.BuildingId = 0;

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.BuildingId);
    }

    [Fact]
    public void Un_equipement_en_double_est_refuse()
    {
        var request = Valid();
        request.EquipmentIds = [1, 1];

        validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.EquipmentIds);
    }
}
