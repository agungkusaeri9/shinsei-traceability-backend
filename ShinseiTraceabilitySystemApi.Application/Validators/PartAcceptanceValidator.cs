using FluentValidation;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Validators;

public class PartAcceptanceCreateValidator : AbstractValidator<PartAcceptanceCreateDto>
{
    public PartAcceptanceCreateValidator()
    {
        RuleFor(x => x.InventoryCode)
            .NotEmpty().WithMessage("Kode inventory wajib diisi.");

        RuleFor(x => x.Quantity)
            .NotNull().WithMessage("Quantity wajib diisi.")
            .GreaterThan(0).WithMessage("Quantity harus lebih besar dari 0.");

        RuleFor(x => x.AreaId)
            .NotNull().WithMessage("Area wajib dipilih.")
            .GreaterThan(0).WithMessage("Area ID tidak valid.");

        RuleFor(x => x.LocationId)
            .NotNull().WithMessage("Location wajib dipilih.")
            .GreaterThan(0).WithMessage("Location ID tidak valid.");

        RuleFor(x => x.SupplierId)
            .GreaterThan(0).When(x => x.SupplierId.HasValue)
            .WithMessage("Supplier ID tidak valid.");

        RuleFor(x => x.CustomerId)
            .GreaterThan(0).When(x => x.CustomerId.HasValue)
            .WithMessage("Customer ID tidak valid.");
    }
}

public class PartAcceptanceUpdateValidator : AbstractValidator<PartAcceptanceUpdateDto>
{
    public PartAcceptanceUpdateValidator()
    {
        RuleFor(x => x.PartId)
            .NotNull().WithMessage("Part ID wajib diisi.")
            .GreaterThan(0).WithMessage("Part ID tidak valid.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity harus lebih besar dari 0.");

        RuleFor(x => x.SupplierId)
            .NotNull().WithMessage("Supplier ID wajib diisi.")
            .GreaterThan(0).WithMessage("Supplier ID tidak valid.");

        RuleFor(x => x.WorkerId)
            .NotNull().WithMessage("Worker ID wajib diisi.")
            .GreaterThan(0).WithMessage("Worker ID tidak valid.");

        RuleFor(x => x.AreaId)
            .GreaterThan(0).When(x => x.AreaId.HasValue)
            .WithMessage("Area ID tidak valid.");

        RuleFor(x => x.LocationId)
            .GreaterThan(0).When(x => x.LocationId.HasValue)
            .WithMessage("Location ID tidak valid.");
    }
}
