using FluentValidation;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Validators;

public class CustomerCreatValidatore : AbstractValidator<CustomerCreateDto>
{
    public CustomerCreatValidatore()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(100).WithMessage("Nama maksimal 100 karakter.");
    }
}

public class CustomerUpdateValidator : AbstractValidator<CustomerUpdateDto>
{
    public CustomerUpdateValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(100).WithMessage("Nama maksimal 100 karakter.");
    }
}