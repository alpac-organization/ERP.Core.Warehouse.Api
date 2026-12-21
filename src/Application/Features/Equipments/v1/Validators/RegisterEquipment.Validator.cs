using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Validators;

public class RegisterEquipmentValidator : BaseRequestValidator<EquipmentCommand>
{
    public RegisterEquipmentValidator()
    {
        RuleFor(x => x.BranchId)
            .NotEmpty().WithMessage("La sucursal es obligatoria.");

        RuleFor(x => x.EquipmentTypeId)
            .NotEmpty().WithMessage("El tipo de equipo es obligatorio.");

        RuleFor(x => x.Brand)
            .NotEmpty().WithMessage("La marca del equipo es obligatoria.")
            .MaximumLength(100).WithMessage("La marca no puede exceder los 100 caracteres.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("El código del equipo es obligatorio.")
            .MaximumLength(50).WithMessage("El código no puede exceder los 50 caracteres.");

        RuleFor(x => x.Year)
            .InclusiveBetween((short)1950, (short)2100)
            .WithMessage("El año debe estar entre 1950 y 2100.");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("El modelo del equipo es obligatorio.")
            .MaximumLength(100).WithMessage("El modelo no puede exceder los 100 caracteres.");

        RuleFor(x => x.SerialNumber)
            .NotEmpty().WithMessage("El número de serie del equipo es obligatorio.")
            .MaximumLength(100).WithMessage("El número de serie no puede exceder los 100 caracteres.");

        RuleFor(x => x.LicensePlate)
            .MaximumLength(20).WithMessage("La placa no puede exceder los 20 caracteres.")
            .When(x => x.LicensePlate is not null);

        RuleFor(x => x.Color)
            .MaximumLength(50).WithMessage("El color no puede exceder los 50 caracteres.")
            .When(x => x.Color is not null);

        RuleFor(x => x.TankCapacityLiters)
            .GreaterThan(0).WithMessage("La capacidad del tanque debe ser mayor a cero.")
            .When(x => x.TankCapacityLiters.HasValue);

        RuleFor(x => x.FuelTypes)
            .NotEmpty().WithMessage("Debe enviarse al menos un tipo de combustible.");

        RuleForEach(x => x.FuelTypes)
            .IsInEnum().WithMessage("Uno o más tipos de combustible no son válidos.");
    }
}