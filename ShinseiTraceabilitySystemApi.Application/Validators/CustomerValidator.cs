using FluentValidation;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Validators;

public class CustomerCreatValidatore : AbstractValidator<CustomerCreateDto>
{
    public CustomerCreatValidatore()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kode wajib diisi.")
            .MaximumLength(50).WithMessage("Kode maksimal 50 karakter.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(100).WithMessage("Nama maksimal 100 karakter.");

        RuleFor(x => x.Address)
            .MaximumLength(100).WithMessage("Alamat maksimal 100 karakter.");

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Telepon maksimal 20 karakter.");

        RuleFor(x => x.Fax)
            .MaximumLength(20).WithMessage("Fax maksimal 20 karakter.");
    }
}

public class CustomerUpdateValidator : AbstractValidator<CustomerUpdateDto>
{
    public CustomerUpdateValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kode wajib diisi.")
            .MaximumLength(50).WithMessage("Kode maksimal 50 karakter.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(100).WithMessage("Nama maksimal 100 karakter.");

        RuleFor(x => x.Address)
            .MaximumLength(100).WithMessage("Alamat maksimal 100 karakter.");

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Telepon maksimal 20 karakter.");

        RuleFor(x => x.Fax)
            .MaximumLength(20).WithMessage("Fax maksimal 20 karakter.");
    }
}
