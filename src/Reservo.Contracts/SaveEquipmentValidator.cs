using FluentValidation;

namespace Reservo.Contracts;

public sealed class SaveEquipmentValidator : AbstractValidator<SaveEquipmentRequest>
{
    public SaveEquipmentValidator()
    {
        RuleFor(request => request.Name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Le nom est obligatoire.")
            .MaximumLength(60).WithMessage("Le nom est limité à 60 caractères.");
    }
}
