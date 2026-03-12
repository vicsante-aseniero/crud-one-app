namespace Contract.Application.Validators;

using FluentValidation;
using Contract.Application.DTOs;

public class CreateAddressValidator : AbstractValidator<CreateAddressDto>
{
    public CreateAddressValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.Street)
            .NotEmpty().WithMessage("Street is required.")
            .MaximumLength(500).WithMessage("Street must not exceed 500 characters.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required.")
            .MaximumLength(200).WithMessage("City must not exceed 200 characters.");

        RuleFor(x => x.State)
            .NotEmpty().WithMessage("State is required.")
            .MaximumLength(100).WithMessage("State must not exceed 100 characters.");

        RuleFor(x => x.ZipCode)
            .NotEmpty().WithMessage("Zip code is required.")
            .MaximumLength(20).WithMessage("Zip code must not exceed 20 characters.");

        RuleFor(x => x.Country)
            .NotEmpty().WithMessage("Country is required.")
            .MaximumLength(100).WithMessage("Country must not exceed 100 characters.");

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("Address type is required.")
            .Must(BeAValidAddressType).WithMessage("Invalid address type. Valid types: Home, Work, Billing, Shipping, Other.");
    }

    private static bool BeAValidAddressType(string type)
        => Enum.TryParse<Contract.Domain.Enums.AddressType>(type, ignoreCase: true, out _);
}
