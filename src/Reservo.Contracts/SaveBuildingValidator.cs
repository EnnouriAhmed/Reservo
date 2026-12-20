using FluentValidation;

namespace Reservo.Contracts;

public sealed class SaveBuildingValidator : AbstractValidator<SaveBuildingRequest>
{
    public SaveBuildingValidator()
    {
        RuleFor(request => request.Name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Le nom est obligatoire.")
            .MaximumLength(60).WithMessage("Le nom est limité à 60 caractères.");

        RuleFor(request => request.Address)
            .Cascade(CascadeMode.Stop)
            .Must(address => !string.IsNullOrWhiteSpace(address)).WithMessage("L'adresse est obligatoire.")
            .MaximumLength(200).WithMessage("L'adresse est limitée à 200 caractères.");
    }
}
