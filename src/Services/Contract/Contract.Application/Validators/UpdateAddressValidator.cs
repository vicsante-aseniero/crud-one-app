namespace Contract.Application.Validators;

using FluentValidation;
using Contract.Application.DTOs;

public class UpdateAddressValidator : AbstractValidator<UpdateAddressDto>
{
    public UpdateAddressValidator()
    {
        RuleFor(x => x.Street)
            .MaximumLength(500).WithMessage("Street must not exceed 500 characters.")
            .When(x => x.Street is not null);

        RuleFor(x => x.City)
            .MaximumLength(200).WithMessage("City must not exceed 200 characters.")
            .When(x => x.City is not null);

        RuleFor(x => x.State)
            .MaximumLength(100).WithMessage("State must not exceed 100 characters.")
            .When(x => x.State is not null);

        RuleFor(x => x.ZipCode)
            .MaximumLength(20).WithMessage("Zip code must not exceed 20 characters.")
            .When(x => x.ZipCode is not null);

        RuleFor(x => x.Country)
            .MaximumLength(100).WithMessage("Country must not exceed 100 characters.")
            .When(x => x.Country is not null);

        RuleFor(x => x.Type)
            .Must(BeAValidAddressType!).WithMessage("Invalid address type.")
            .When(x => x.Type is not null);
    }

    private static bool BeAValidAddressType(string type)
        => Enum.TryParse<Contract.Domain.Enums.AddressType>(type, ignoreCase: true, out _);
}
