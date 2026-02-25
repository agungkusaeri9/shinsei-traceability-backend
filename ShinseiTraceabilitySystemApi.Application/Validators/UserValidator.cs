using FluentValidation;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Validators;

public class UserCreateValidator : AbstractValidator<UserCreateDto>
{
    public UserCreateValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(100).WithMessage("Nama maksimal 100 karakter.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Code wajib diisi.")
            .MinimumLength(3).WithMessage("Code minimal 3 karakter.")
            .MaximumLength(30).WithMessage("Code maksimal 30 karakter.");

        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username wajib diisi.")
            .MinimumLength(3).WithMessage("Username minimal 3 karakter.")
            .MaximumLength(50).WithMessage("Username maksimal 50 karakter.");

        RuleFor(x => x.RoleId)
            .NotEmpty().WithMessage("Role wajib dipilih.")
            .GreaterThan(0).WithMessage("Role tidak valid.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password wajib diisi.")
            .MinimumLength(6).WithMessage("Password minimal 6 karakter.");

        RuleFor(x => x.PasswordConfirmation)
            .NotEmpty().WithMessage("Konfirmasi password wajib diisi.")
            .Equal(x => x.Password)
            .WithMessage("Konfirmasi password tidak sama.");
    }
}

public class UserUpdateValidator : AbstractValidator<UserUpdateDto>
{
    public UserUpdateValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama wajib diisi.")
            .MinimumLength(3).WithMessage("Nama minimal 3 karakter.")
            .MaximumLength(100).WithMessage("Nama maksimal 100 karakter.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Code wajib diisi.")
            .MinimumLength(3).WithMessage("Code minimal 3 karakter.")
            .MaximumLength(30).WithMessage("Code maksimal 30 karakter.");

        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username wajib diisi.")
            .MinimumLength(3).WithMessage("Username minimal 3 karakter.")
            .MaximumLength(50).WithMessage("Username maksimal 50 karakter.");

        RuleFor(x => x.RoleId)
            .NotEmpty().WithMessage("Role wajib dipilih.")
            .GreaterThan(0).WithMessage("Role tidak valid.");

        // Password OPTIONAL
        When(x => !string.IsNullOrWhiteSpace(x.Password), () =>
        {
            RuleFor(x => x.Password)
                .MinimumLength(6)
                .WithMessage("Password minimal 6 karakter.");

            RuleFor(x => x.PasswordConfirmation)
                .NotEmpty()
                .WithMessage("Konfirmasi password wajib diisi.")
                .Equal(x => x.Password)
                .WithMessage("Konfirmasi password tidak sama.");
        });
    }
}