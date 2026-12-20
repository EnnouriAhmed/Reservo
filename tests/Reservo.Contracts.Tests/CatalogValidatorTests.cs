using FluentValidation.TestHelper;

namespace Reservo.Contracts.Tests;

public class CatalogValidatorTests
{
    private readonly SaveBuildingValidator buildingValidator = new();
    private readonly SaveEquipmentValidator equipmentValidator = new();

    [Fact]
    public void Un_batiment_correct_est_accepte()
    {
        var request = new SaveBuildingRequest { Name = "Bâtiment Cèdre", Address = "1 rue de Paris, 59000 Lille" };

        buildingValidator.TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Un_batiment_sans_nom_ni_adresse_est_refuse()
    {
        var result = buildingValidator.TestValidate(new SaveBuildingRequest { Name = " ", Address = "" });

        result.ShouldHaveValidationErrorFor(request => request.Name);
        result.ShouldHaveValidationErrorFor(request => request.Address);
    }

    [Fact]
    public void Un_nom_de_batiment_trop_long_est_refuse()
    {
        var request = new SaveBuildingRequest { Name = new string('a', 61), Address = "1 rue de Paris" };

        buildingValidator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Name);
    }

    [Fact]
    public void Un_equipement_correct_est_accepte()
    {
        equipmentValidator.TestValidate(new SaveEquipmentRequest { Name = "Enceinte" })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Un_equipement_sans_nom_est_refuse()
    {
        equipmentValidator.TestValidate(new SaveEquipmentRequest { Name = "" })
            .ShouldHaveValidationErrorFor(request => request.Name);
    }
}
