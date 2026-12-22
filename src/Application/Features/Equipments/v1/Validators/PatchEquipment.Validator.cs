using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Validators;

public class PatchEquipmentValidator : BaseRequestValidator<PatchEquipmentCommand>
{
    public PatchEquipmentValidator()
    {
        RuleFor(x => x.BranchId)
            .NotEmpty().When(x => x.BranchId.HasValue);

        RuleFor(x => x.EquipmentTypeId)
            .NotEmpty().When(x => x.EquipmentTypeId.HasValue);

        RuleFor(x => x.Brand)
            .MaximumLength(100).When(x => x.Brand is not null);

        RuleFor(x => x.Code)
            .MaximumLength(50).When(x => x.Code is not null);

        RuleFor(x => x.Year)
            .InclusiveBetween((short)1950, (short)2100)
            .When(x => x.Year.HasValue)
            .WithMessage("El año debe estar entre 1950 y 2100.");

        RuleFor(x => x.Model)
            .MaximumLength(100).When(x => x.Model is not null);

        RuleFor(x => x.SerialNumber)
            .MaximumLength(100).When(x => x.SerialNumber is not null);

        RuleFor(x => x.LicensePlate)
            .MaximumLength(20).When(x => x.LicensePlate is not null);

        RuleFor(x => x.Color)
            .MaximumLength(50).When(x => x.Color is not null);

        RuleFor(x => x.TankCapacityLiters)
            .GreaterThan(0).When(x => x.TankCapacityLiters.HasValue)
            .WithMessage("La capacidad del tanque debe ser mayor a cero.");

        RuleFor(x => x.Status)
            .IsInEnum().When(x => x.Status.HasValue);

        RuleFor(x => x.FuelTypes)
            .NotEmpty().When(x => x.FuelTypes is not null)
            .WithMessage("Si actualizas los combustibles, debe haber al menos uno.");

        RuleForEach(x => x.FuelTypes!)
            .IsInEnum().When(x => x.FuelTypes is not null)
            .WithMessage("Uno o más tipos de combustible no son válidos.");
    }
}