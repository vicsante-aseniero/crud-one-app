namespace Identity.Grpc.Services;

using BuildingBlocks.Protos.Identity;
using ServerCallContext = global::Grpc.Core.ServerCallContext;
using Identity.Application.Interfaces;

public class IdentityGrpcService : IdentityGrpc.IdentityGrpcBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<IdentityGrpcService> _logger;

    public IdentityGrpcService(
        IAuthService authService,
        ILogger<IdentityGrpcService> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    public override async Task<ValidateTokenResponse> ValidateToken(
        ValidateTokenRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC ValidateToken called");

        var isValid = await _authService.ValidateTokenAsync(request.Token);

        return new ValidateTokenResponse
        {
            IsValid = isValid
        };
    }

    public override async Task<UserResponse> GetUser(
        GetUserRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetUser called for {UserId}", request.UserId);

        var user = await _authService.GetUserByIdAsync(Guid.Parse(request.UserId));

        return new UserResponse
        {
            Id = user.Id.ToString(),
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role,
            IsActive = user.IsActive
        };
    }

    public override async Task<UsersResponse> GetUsersByIds(
        GetUsersByIdsRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetUsersByIds called for {Count} users", request.UserIds.Count);

        var response = new UsersResponse();

        foreach (var userId in request.UserIds)
        {
            try
            {
                var user = await _authService.GetUserByIdAsync(Guid.Parse(userId));
                response.Users.Add(new UserResponse
                {
                    Id = user.Id.ToString(),
                    Username = user.Username,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Role = user.Role,
                    IsActive = user.IsActive
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch user {UserId}", userId);
            }
        }

        return response;
    }
}
