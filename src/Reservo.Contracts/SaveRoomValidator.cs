using FluentValidation;

namespace Reservo.Contracts;

public sealed class SaveRoomValidator : AbstractValidator<SaveRoomRequest>
{
    public SaveRoomValidator()
    {
        RuleFor(request => request.Name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Le nom est obligatoire.")
            .MaximumLength(60).WithMessage("Le nom est limité à 60 caractères.");

        RuleFor(request => request.Description)
            .MaximumLength(500).WithMessage("La description est limitée à 500 caractères.");

        RuleFor(request => request.Capacity)
            .InclusiveBetween(1, 500).WithMessage("La capacité doit être entre 1 et 500 personnes.");

        RuleFor(request => request.BuildingId)
            .GreaterThan(0).WithMessage("Le bâtiment est obligatoire.");

        RuleFor(request => request.EquipmentIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Un équipement ne peut être sélectionné qu'une fois.");
    }
}
