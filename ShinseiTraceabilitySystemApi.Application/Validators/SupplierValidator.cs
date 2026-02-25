using FluentValidation;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Validators;

public class SupplierCreateValidator : AbstractValidator<SupplierCreateDto>
{
    public SupplierCreateValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kode wajib diisi.")
            .MaximumLength(50).WithMessage("Kode maksimal 50 karakter.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(50).WithMessage("Nama maksimal 50 karakter.");

        RuleFor(x => x.Address)
            .MaximumLength(100).WithMessage("Alamat maksimal 100 karakter.");

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Telepon maksimal 20 karakter.");

        RuleFor(x => x.Fax)
            .MaximumLength(20).WithMessage("Fax maksimal 20 karakter.");
    }
}

public class SupplierUpdateValidator : AbstractValidator<SupplierUpdateDto>
{
    public SupplierUpdateValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kode wajib diisi.")
            .MaximumLength(50).WithMessage("Kode maksimal 50 karakter.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(50).WithMessage("Nama maksimal 50 karakter.");

        RuleFor(x => x.Address)
            .MaximumLength(100).WithMessage("Alamat maksimal 100 karakter.");

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Telepon maksimal 20 karakter.");

        RuleFor(x => x.Fax)
            .MaximumLength(20).WithMessage("Fax maksimal 20 karakter.");
    }
}
