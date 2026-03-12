namespace Contract.Grpc.Services;

using BuildingBlocks.Protos.Contract;
using Contract.Application.Interfaces;
using ServerCallContext = global::Grpc.Core.ServerCallContext;

public class ContractGrpcService : ContractGrpc.ContractGrpcBase
{
    private readonly IAddressService _addressService;
    private readonly IPhoneService _phoneService;
    private readonly ILogger<ContractGrpcService> _logger;

    public ContractGrpcService(
        IAddressService addressService,
        IPhoneService phoneService,
        ILogger<ContractGrpcService> logger)
    {
        _addressService = addressService;
        _phoneService = phoneService;
        _logger = logger;
    }

    public override async Task<AddressesResponse> GetAddressesByUserId(
        GetByUserIdRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetAddressesByUserId called for {UserId}", request.UserId);

        var addresses = await _addressService.GetByUserIdAsync(Guid.Parse(request.UserId));
        var response = new AddressesResponse();

        foreach (var addr in addresses)
        {
            response.Addresses.Add(new AddressResponse
            {
                Id = addr.Id.ToString(),
                UserId = addr.UserId.ToString(),
                Street = addr.Street,
                City = addr.City,
                State = addr.State,
                ZipCode = addr.ZipCode,
                Country = addr.Country,
                Type = addr.Type,
                IsPrimary = addr.IsPrimary
            });
        }

        return response;
    }

    public override async Task<PhonesResponse> GetPhonesByUserId(
        GetByUserIdRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetPhonesByUserId called for {UserId}", request.UserId);

        var phones = await _phoneService.GetByUserIdAsync(Guid.Parse(request.UserId));
        var response = new PhonesResponse();

        foreach (var phone in phones)
        {
            response.Phones.Add(new PhoneResponse
            {
                Id = phone.Id.ToString(),
                UserId = phone.UserId.ToString(),
                Number = phone.Number,
                CountryCode = phone.CountryCode,
                Type = phone.Type,
                IsPrimary = phone.IsPrimary
            });
        }

        return response;
    }

    public override async Task<UserContactInfoResponse> GetUserContactInfo(
        GetByUserIdRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetUserContactInfo called for {UserId}", request.UserId);

        var addressesResponse = await GetAddressesByUserId(request, context);
        var phonesResponse = await GetPhonesByUserId(request, context);

        return new UserContactInfoResponse
        {
            Addresses = { addressesResponse.Addresses },
            Phones = { phonesResponse.Phones }
        };
    }
}
