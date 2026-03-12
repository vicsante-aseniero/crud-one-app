namespace Contract.Application.Validators;

using FluentValidation;
using Contract.Application.DTOs;

public class UpdatePhoneValidator : AbstractValidator<UpdatePhoneDto>
{
    public UpdatePhoneValidator()
    {
        RuleFor(x => x.Number)
            .MaximumLength(50).WithMessage("Phone number must not exceed 50 characters.")
            .Matches(@"^[\d\s\-\+\(\)]+$").WithMessage("Phone number contains invalid characters.")
            .When(x => x.Number is not null);

        RuleFor(x => x.CountryCode)
            .MaximumLength(10).WithMessage("Country code must not exceed 10 characters.")
            .Matches(@"^\+\d{1,4}$").WithMessage("Country code must start with + followed by 1-4 digits.")
            .When(x => x.CountryCode is not null);

        RuleFor(x => x.Type)
            .Must(BeAValidPhoneType!).WithMessage("Invalid phone type.")
            .When(x => x.Type is not null);
    }

    private static bool BeAValidPhoneType(string type)
        => Enum.TryParse<Contract.Domain.Enums.PhoneType>(type, ignoreCase: true, out _);
}
