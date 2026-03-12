namespace Contract.Application.Validators;

using FluentValidation;
using Contract.Application.DTOs;

public class CreatePhoneValidator : AbstractValidator<CreatePhoneDto>
{
    public CreatePhoneValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.Number)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(50).WithMessage("Phone number must not exceed 50 characters.")
            .Matches(@"^[\d\s\-\+\(\)]+$").WithMessage("Phone number contains invalid characters.");

        RuleFor(x => x.CountryCode)
            .NotEmpty().WithMessage("Country code is required.")
            .MaximumLength(10).WithMessage("Country code must not exceed 10 characters.")
            .Matches(@"^\+\d{1,4}$").WithMessage("Country code must start with + followed by 1-4 digits.");

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("Phone type is required.")
            .Must(BeAValidPhoneType).WithMessage("Invalid phone type. Valid types: Mobile, Home, Work, Fax, Other.");
    }

    private static bool BeAValidPhoneType(string type)
        => Enum.TryParse<Contract.Domain.Enums.PhoneType>(type, ignoreCase: true, out _);
}
