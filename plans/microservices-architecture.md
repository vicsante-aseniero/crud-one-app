# .NET 8.0 Microservices Architecture Plan

> Complete implementation plan for User, Address, and Phones microservices with API Gateways

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Directory Structure](#directory-structure)
- [Files to Remove](#files-to-remove-from-initial-template)
- [Files to Add](#files-to-add)
- [Service Definitions](#service-definitions)
- [Building Blocks](#building-blocks)
- [API Gateways](#api-gateways)
- [gRPC Internal Communication](#grpc-internal-communication)
- [Test Projects](#test-projects)
- [VS Code Configuration](#vs-code-configuration)
- [Database Schema](#database-schema)
- [Implementation Details](#implementation-details)

---

## Architecture Overview

```mermaid
graph TB
    subgraph Client Layer
        UI[Angular 20.1 UI<br/>Port 4200]
    end

    subgraph API Gateway Layer
        YARP[YARP Gateway<br/>Port 5100]
        OCELOT[Ocelot Gateway<br/>Port 5200]
    end

    subgraph External API Layer - REST
        IDENTITY_API[Identity.Api<br/>Port 5010]
        CONTRACT_API[Contract.Api<br/>Port 5020]
    end

    subgraph Internal Communication - gRPC
        IDENTITY_GRPC[Identity.Grpc<br/>Port 5011]
        CONTRACT_GRPC[Contract.Grpc<br/>Port 5021]
    end

    subgraph Shared Libraries
        BB_COMMON[BuildingBlocks.Common]
        BB_AUTH[BuildingBlocks.Authentication]
    end

    subgraph Data Layer
        DB[CrudBlogDb<br/>MS SQL Server<br/>Port 1433]
    end

    UI -->|HTTP| YARP
    UI -->|HTTP| OCELOT
    YARP -->|Route| IDENTITY_API
    YARP -->|Route| CONTRACT_API
    OCELOT -->|Route| IDENTITY_API
    OCELOT -->|Route| CONTRACT_API
    IDENTITY_API -->|gRPC| CONTRACT_GRPC
    CONTRACT_API -->|gRPC| IDENTITY_GRPC
    IDENTITY_API --> DB
    CONTRACT_API --> DB
    IDENTITY_GRPC --> DB
    CONTRACT_GRPC --> DB
    IDENTITY_API -.-> BB_COMMON
    IDENTITY_API -.-> BB_AUTH
    CONTRACT_API -.-> BB_COMMON
    CONTRACT_API -.-> BB_AUTH
```

### Service Responsibilities

| Service | Module | External API | Internal gRPC | Responsibility |
|---------|--------|-------------|---------------|----------------|
| **IdentityService** | `user` | REST `/api/auth/*` | gRPC `IdentityGrpc` | Register, Login, JWT, PasswordHash/Salt, User CRUD |
| **ContractService** | `address`, `phones` | REST `/api/contracts/*` | gRPC `ContractGrpc` | Address CRUD, Phone CRUD, Contact management |

### Communication Patterns

| Direction | Protocol | Use Case |
|-----------|----------|----------|
| Client → Gateway | HTTP/REST | All external requests routed through gateway |
| Gateway → Service API | HTTP/REST | Gateway forwards to appropriate microservice |
| Service → Service | gRPC/HTTP2 | Internal calls e.g. Contract verifies user via Identity gRPC |
| Service → Database | TCP/1433 | EF Core to shared CrudBlogDb |

---

## Directory Structure

### Complete Target Structure

```
crud-blog-app/
├── crud-app.sln                           # Updated solution file
├── Directory.Build.props                   # Shared MSBuild properties
├── Directory.Packages.props                # Central Package Management
│
├── src/
│   ├── BuildingBlocks/
│   │   ├── BuildingBlocks.Common/
│   │   │   ├── BuildingBlocks.Common.csproj
│   │   │   ├── Exceptions/
│   │   │   │   ├── NotFoundException.cs
│   │   │   │   ├── BadRequestException.cs
│   │   │   │   └── UnauthorizedException.cs
│   │   │   ├── Extensions/
│   │   │   │   ├── ServiceCollectionExtensions.cs
│   │   │   │   └── StringExtensions.cs
│   │   │   ├── Interfaces/
│   │   │   │   ├── IRepository.cs
│   │   │   │   ├── IUnitOfWork.cs
│   │   │   │   └── IAuditableEntity.cs
│   │   │   ├── Models/
│   │   │   │   ├── BaseEntity.cs
│   │   │   │   ├── AuditableEntity.cs
│   │   │   │   ├── ApiResponse.cs
│   │   │   │   └── PaginatedResult.cs
│   │   │   ├── Middleware/
│   │   │   │   ├── ExceptionHandlingMiddleware.cs
│   │   │   │   └── RequestLoggingMiddleware.cs
│   │   │   └── Behaviors/
│   │   │       └── ValidationBehavior.cs
│   │   │
│   │   └── BuildingBlocks.Authentication/
│   │       ├── BuildingBlocks.Authentication.csproj
│   │       ├── Extensions/
│   │       │   └── AuthenticationExtensions.cs
│   │       ├── Handlers/
│   │       │   └── JwtTokenHandler.cs
│   │       ├── Models/
│   │       │   ├── JwtSettings.cs
│   │       │   └── TokenResponse.cs
│   │       ├── Services/
│   │       │   ├── IPasswordService.cs
│   │       │   └── PasswordService.cs
│   │       └── Helpers/
│   │           └── PasswordHelper.cs
│   │
│   ├── Services/
│   │   ├── Identity/
│   │   │   ├── Identity.Domain/
│   │   │   │   ├── Identity.Domain.csproj
│   │   │   │   ├── Entities/
│   │   │   │   │   └── User.cs
│   │   │   │   └── Enums/
│   │   │   │       └── UserRole.cs
│   │   │   │
│   │   │   ├── Identity.Application/
│   │   │   │   ├── Identity.Application.csproj
│   │   │   │   ├── DTOs/
│   │   │   │   │   ├── RegisterRequestDto.cs
│   │   │   │   │   ├── LoginRequestDto.cs
│   │   │   │   │   ├── LoginResponseDto.cs
│   │   │   │   │   ├── UserDto.cs
│   │   │   │   │   └── UpdateUserDto.cs
│   │   │   │   ├── Interfaces/
│   │   │   │   │   ├── IAuthService.cs
│   │   │   │   │   └── IUserRepository.cs
│   │   │   │   ├── Services/
│   │   │   │   │   └── AuthService.cs
│   │   │   │   ├── Mappings/
│   │   │   │   │   └── UserMappingProfile.cs
│   │   │   │   └── Validators/
│   │   │   │       ├── RegisterRequestValidator.cs
│   │   │   │       └── LoginRequestValidator.cs
│   │   │   │
│   │   │   ├── Identity.Infrastructure/
│   │   │   │   ├── Identity.Infrastructure.csproj
│   │   │   │   ├── Data/
│   │   │   │   │   ├── IdentityDbContext.cs
│   │   │   │   │   └── Migrations/
│   │   │   │   └── Repositories/
│   │   │   │       └── UserRepository.cs
│   │   │   │
│   │   │   ├── Identity.Api/
│   │   │   │   ├── Identity.Api.csproj
│   │   │   │   ├── Program.cs
│   │   │   │   ├── appsettings.json
│   │   │   │   ├── appsettings.Development.json
│   │   │   │   ├── Controllers/
│   │   │   │   │   └── AuthController.cs
│   │   │   │   └── Properties/
│   │   │   │       └── launchSettings.json
│   │   │   │
│   │   │   └── Identity.Grpc/
│   │   │       ├── Identity.Grpc.csproj
│   │   │       ├── Program.cs
│   │   │       ├── appsettings.json
│   │   │       ├── appsettings.Development.json
│   │   │       ├── Protos/
│   │   │       │   └── identity.proto
│   │   │       ├── Services/
│   │   │       │   └── IdentityGrpcService.cs
│   │   │       └── Properties/
│   │   │           └── launchSettings.json
│   │   │
│   │   └── Contract/
│   │       ├── Contract.Domain/
│   │       │   ├── Contract.Domain.csproj
│   │       │   ├── Entities/
│   │       │   │   ├── Address.cs
│   │       │   │   └── Phone.cs
│   │       │   └── Enums/
│   │       │       ├── AddressType.cs
│   │       │       └── PhoneType.cs
│   │       │
│   │       ├── Contract.Application/
│   │       │   ├── Contract.Application.csproj
│   │       │   ├── DTOs/
│   │       │   │   ├── AddressDto.cs
│   │       │   │   ├── CreateAddressDto.cs
│   │       │   │   ├── UpdateAddressDto.cs
│   │       │   │   ├── PhoneDto.cs
│   │       │   │   ├── CreatePhoneDto.cs
│   │       │   │   └── UpdatePhoneDto.cs
│   │       │   ├── Interfaces/
│   │       │   │   ├── IAddressService.cs
│   │       │   │   ├── IPhoneService.cs
│   │       │   │   ├── IAddressRepository.cs
│   │       │   │   └── IPhoneRepository.cs
│   │       │   ├── Services/
│   │       │   │   ├── AddressService.cs
│   │       │   │   └── PhoneService.cs
│   │       │   ├── Mappings/
│   │       │   │   └── ContractMappingProfile.cs
│   │       │   └── Validators/
│   │       │       ├── CreateAddressValidator.cs
│   │       │       ├── CreatePhoneValidator.cs
│   │       │       ├── UpdateAddressValidator.cs
│   │       │       └── UpdatePhoneValidator.cs
│   │       │
│   │       ├── Contract.Infrastructure/
│   │       │   ├── Contract.Infrastructure.csproj
│   │       │   ├── Data/
│   │       │   │   ├── ContractDbContext.cs
│   │       │   │   └── Migrations/
│   │       │   └── Repositories/
│   │       │       ├── AddressRepository.cs
│   │       │       └── PhoneRepository.cs
│   │       │
│   │       ├── Contract.Api/
│   │       │   ├── Contract.Api.csproj
│   │       │   ├── Program.cs
│   │       │   ├── appsettings.json
│   │       │   ├── appsettings.Development.json
│   │       │   ├── Controllers/
│   │       │   │   ├── AddressController.cs
│   │       │   │   └── PhoneController.cs
│   │       │   └── Properties/
│   │       │       └── launchSettings.json
│   │       │
│   │       └── Contract.Grpc/
│   │           ├── Contract.Grpc.csproj
│   │           ├── Program.cs
│   │           ├── appsettings.json
│   │           ├── appsettings.Development.json
│   │           ├── Protos/
│   │           │   └── contract.proto
│   │           ├── Services/
│   │           │   ├── AddressGrpcService.cs
│   │           │   └── PhoneGrpcService.cs
│   │           └── Properties/
│   │               └── launchSettings.json
│   │
│   └── ApiGateways/
│       ├── Gateway.Yarp/
│       │   ├── Gateway.Yarp.csproj
│       │   ├── Program.cs
│       │   ├── appsettings.json
│       │   ├── appsettings.Development.json
│       │   └── Properties/
│       │       └── launchSettings.json
│       │
│       └── Gateway.Ocelot/
│           ├── Gateway.Ocelot.csproj
│           ├── Program.cs
│           ├── appsettings.json
│           ├── appsettings.Development.json
│           ├── ocelot.json
│           ├── ocelot.Development.json
│           └── Properties/
│               └── launchSettings.json
│
├── tests/
│   ├── Identity.UnitTests/
│   │   ├── Identity.UnitTests.csproj
│   │   ├── Services/
│   │   │   └── AuthServiceTests.cs
│   │   ├── Controllers/
│   │   │   └── AuthControllerTests.cs
│   │   └── Helpers/
│   │       └── PasswordHelperTests.cs
│   │
│   ├── Identity.IntegrationTests/
│   │   ├── Identity.IntegrationTests.csproj
│   │   ├── CustomWebApplicationFactory.cs
│   │   └── Endpoints/
│   │       └── AuthEndpointsTests.cs
│   │
│   ├── Contract.UnitTests/
│   │   ├── Contract.UnitTests.csproj
│   │   ├── Services/
│   │   │   ├── AddressServiceTests.cs
│   │   │   └── PhoneServiceTests.cs
│   │   └── Controllers/
│   │       ├── AddressControllerTests.cs
│   │       └── PhoneControllerTests.cs
│   │
│   └── Contract.IntegrationTests/
│       ├── Contract.IntegrationTests.csproj
│       ├── CustomWebApplicationFactory.cs
│       └── Endpoints/
│           ├── AddressEndpointsTests.cs
│           └── PhoneEndpointsTests.cs
│
├── .vscode/
│   ├── launch.json                          # Updated with all services
│   └── tasks.json                           # Updated with all build/watch tasks
│
├── .devcontainer/                           # Existing - updated ports
│
├── ui/                                      # Existing Angular frontend
│
├── api/                                     # REMOVE template contents
│   └── (replaced by src/Services/*/Api)
│
└── grpc/                                    # REMOVE template contents
    └── (replaced by src/Services/*/Grpc)
```

---

## Files to Remove from Initial Template

These files from the default .NET 8.0 Web API template will be **removed or replaced**:

### `api/` directory (old REST API)

| File | Reason |
|------|--------|
| [`api/Program.cs`](api/Program.cs) | Replaced by `src/Services/Identity/Identity.Api/Program.cs` and `src/Services/Contract/Contract.Api/Program.cs` |
| [`api/blog-api.csproj`](api/blog-api.csproj) | Replaced by per-service `.csproj` files |
| [`api/blog-api.http`](api/blog-api.http) | Replaced by per-service `.http` test files |
| [`api/appsettings.json`](api/appsettings.json) | Replaced by per-service config |
| [`api/appsettings.Development.json`](api/appsettings.Development.json) | Replaced by per-service config |
| [`api/Properties/launchSettings.json`](api/Properties/launchSettings.json) | Replaced by per-service launch settings |

### `grpc/` directory (old gRPC service)

| File | Reason |
|------|--------|
| [`grpc/Program.cs`](grpc/Program.cs) | Replaced by `src/Services/Identity/Identity.Grpc/Program.cs` and `src/Services/Contract/Contract.Grpc/Program.cs` |
| [`grpc/blog-grpc.csproj`](grpc/blog-grpc.csproj) | Replaced by per-service `.csproj` files |
| [`grpc/Protos/greet.proto`](grpc/Protos/greet.proto) | Replaced by `identity.proto` and `contract.proto` |
| [`grpc/Services/GreeterService.cs`](grpc/Services/GreeterService.cs) | Replaced by domain-specific gRPC services |
| [`grpc/appsettings.json`](grpc/appsettings.json) | Replaced by per-service config |
| [`grpc/appsettings.Development.json`](grpc/appsettings.Development.json) | Replaced by per-service config |
| [`grpc/Properties/launchSettings.json`](grpc/Properties/launchSettings.json) | Replaced by per-service launch settings |

### Solution file

| File | Action |
|------|--------|
| [`crud-app.sln`](crud-app.sln) | **Rewrite** — remove old `blog-api` and `blog-grpc` project references; add all new projects |

---

## Files to Add

> Total new files: ~100+ files across all projects

### Summary by Project

| Project | New Files | Key Contents |
|---------|-----------|-------------|
| `BuildingBlocks.Common` | 12 | Base entities, interfaces, exceptions, middleware |
| `BuildingBlocks.Authentication` | 7 | JWT handler, password hashing, auth extensions |
| `Identity.Domain` | 3 | User entity, UserRole enum |
| `Identity.Application` | 8 | DTOs, AuthService, validators, mappings |
| `Identity.Infrastructure` | 3 | DbContext, UserRepository |
| `Identity.Api` | 5 | Program.cs, AuthController, config |
| `Identity.Grpc` | 5 | Program.cs, proto, gRPC service, config |
| `Contract.Domain` | 5 | Address/Phone entities, enums |
| `Contract.Application` | 12 | DTOs, services, validators, mappings |
| `Contract.Infrastructure` | 4 | DbContext, repositories |
| `Contract.Api` | 6 | Program.cs, controllers, config |
| `Contract.Grpc` | 6 | Program.cs, proto, gRPC services, config |
| `Gateway.Yarp` | 4 | Program.cs, YARP config |
| `Gateway.Ocelot` | 6 | Program.cs, Ocelot config |
| `Identity.UnitTests` | 4 | Service, controller, helper tests |
| `Identity.IntegrationTests` | 3 | WebApplicationFactory, endpoint tests |
| `Contract.UnitTests` | 5 | Service and controller tests |
| `Contract.IntegrationTests` | 4 | WebApplicationFactory, endpoint tests |
| Root config | 3 | `Directory.Build.props`, `Directory.Packages.props`, updated `.sln` |

---

## Service Definitions

### IdentityService

#### Domain Model — [`User.cs`](src/Services/Identity/Identity.Domain/Entities/User.cs)

```csharp
namespace Identity.Domain.Entities;

using BuildingBlocks.Common.Models;

public class User : AuditableEntity
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsActive { get; set; } = true;
}
```

#### DTOs

```csharp
// RegisterRequestDto.cs
public record RegisterRequestDto(
    string Username,
    string Email,
    string Password,
    string ConfirmPassword,
    string FirstName,
    string LastName);

// LoginRequestDto.cs
public record LoginRequestDto(
    string Email,
    string Password);

// LoginResponseDto.cs
public record LoginResponseDto(
    string Token,
    string RefreshToken,
    DateTime Expiration,
    UserDto User);

// UserDto.cs
public record UserDto(
    Guid Id,
    string Username,
    string Email,
    string FirstName,
    string LastName,
    string Role,
    bool IsActive);
```

#### Service Interface — [`IAuthService.cs`](src/Services/Identity/Identity.Application/Interfaces/IAuthService.cs)

```csharp
namespace Identity.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request);
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
    Task<UserDto> GetUserByIdAsync(Guid userId);
    Task<IEnumerable<UserDto>> GetAllUsersAsync();
    Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserDto request);
    Task<bool> DeleteUserAsync(Guid userId);
    Task<bool> ValidateTokenAsync(string token);
}
```

#### Service Implementation — [`AuthService.cs`](src/Services/Identity/Identity.Application/Services/AuthService.cs)

```csharp
namespace Identity.Application.Services;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using BuildingBlocks.Authentication.Services;
using BuildingBlocks.Authentication.Handlers;
using BuildingBlocks.Common.Exceptions;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly JwtTokenHandler _jwtTokenHandler;

    public AuthService(
        IUserRepository userRepository,
        IPasswordService passwordService,
        JwtTokenHandler jwtTokenHandler)
    {
        _userRepository = userRepository;
        _passwordService = passwordService;
        _jwtTokenHandler = jwtTokenHandler;
    }

    public async Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        // Check if user already exists
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser is not null)
            throw new BadRequestException("User with this email already exists.");

        // Create password hash and salt
        _passwordService.CreatePasswordHash(
            request.Password,
            out byte[] passwordHash,
            out byte[] passwordSalt);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            Role = UserRole.User,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        // Generate JWT token
        var token = _jwtTokenHandler.GenerateToken(user);

        return new LoginResponseDto(
            Token: token.Token,
            RefreshToken: token.RefreshToken,
            Expiration: token.Expiration,
            User: MapToDto(user));
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email)
            ?? throw new NotFoundException("User not found.");

        if (!user.IsActive)
            throw new UnauthorizedException("User account is deactivated.");

        // Verify password
        if (!_passwordService.VerifyPasswordHash(
            request.Password, user.PasswordHash, user.PasswordSalt))
            throw new UnauthorizedException("Invalid credentials.");

        // Generate JWT token
        var token = _jwtTokenHandler.GenerateToken(user);

        return new LoginResponseDto(
            Token: token.Token,
            RefreshToken: token.RefreshToken,
            Expiration: token.Expiration,
            User: MapToDto(user));
    }

    public async Task<UserDto> GetUserByIdAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException($"User with ID {userId} not found.");
        return MapToDto(user);
    }

    public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(MapToDto);
    }

    public async Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserDto request)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException($"User with ID {userId} not found.");

        user.FirstName = request.FirstName ?? user.FirstName;
        user.LastName = request.LastName ?? user.LastName;
        user.Username = request.Username ?? user.Username;
        user.UpdatedAt = DateTime.UtcNow;

        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();

        return MapToDto(user);
    }

    public async Task<bool> DeleteUserAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException($"User with ID {userId} not found.");

        user.IsActive = false; // Soft delete
        user.UpdatedAt = DateTime.UtcNow;
        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();

        return true;
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        return await Task.FromResult(_jwtTokenHandler.ValidateToken(token));
    }

    private static UserDto MapToDto(User user) => new(
        Id: user.Id,
        Username: user.Username,
        Email: user.Email,
        FirstName: user.FirstName,
        LastName: user.LastName,
        Role: user.Role.ToString(),
        IsActive: user.IsActive);
}
```

#### Controller — [`AuthController.cs`](src/Services/Identity/Identity.Api/Controllers/AuthController.cs)

```csharp
namespace Identity.Api.Controllers;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        var result = await _authService.RegisterAsync(request);
        return CreatedAtAction(
            nameof(GetUser),
            new { id = result.User.Id },
            ApiResponse<LoginResponseDto>.Success(result, "User registered successfully."));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 401)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(ApiResponse<LoginResponseDto>.Success(result, "Login successful."));
    }

    [Authorize]
    [HttpGet("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetUser(Guid id)
    {
        var result = await _authService.GetUserByIdAsync(id);
        return Ok(ApiResponse<UserDto>.Success(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UserDto>>), 200)]
    public async Task<IActionResult> GetAllUsers()
    {
        var result = await _authService.GetAllUsersAsync();
        return Ok(ApiResponse<IEnumerable<UserDto>>.Success(result));
    }

    [Authorize]
    [HttpPut("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto request)
    {
        var result = await _authService.UpdateUserAsync(id, request);
        return Ok(ApiResponse<UserDto>.Success(result, "User updated successfully."));
    }

    [Authorize]
    [HttpDelete("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var result = await _authService.DeleteUserAsync(id);
        return Ok(ApiResponse<bool>.Success(result, "User deactivated successfully."));
    }
}
```

---

### ContractService

#### Domain Models

```csharp
// Address.cs
namespace Contract.Domain.Entities;

using BuildingBlocks.Common.Models;

public class Address : AuditableEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public AddressType Type { get; set; } = AddressType.Home;
    public bool IsPrimary { get; set; }
}

// Phone.cs
namespace Contract.Domain.Entities;

using BuildingBlocks.Common.Models;

public class Phone : AuditableEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "+1";
    public PhoneType Type { get; set; } = PhoneType.Mobile;
    public bool IsPrimary { get; set; }
}
```

#### DTOs

```csharp
// AddressDto.cs
public record AddressDto(
    Guid Id, Guid UserId, string Street, string City,
    string State, string ZipCode, string Country,
    string Type, bool IsPrimary);

// CreateAddressDto.cs
public record CreateAddressDto(
    Guid UserId, string Street, string City,
    string State, string ZipCode, string Country,
    string Type, bool IsPrimary);

// UpdateAddressDto.cs
public record UpdateAddressDto(
    string? Street, string? City, string? State,
    string? ZipCode, string? Country, string? Type,
    bool? IsPrimary);

// PhoneDto.cs
public record PhoneDto(
    Guid Id, Guid UserId, string Number,
    string CountryCode, string Type, bool IsPrimary);

// CreatePhoneDto.cs
public record CreatePhoneDto(
    Guid UserId, string Number, string CountryCode,
    string Type, bool IsPrimary);

// UpdatePhoneDto.cs
public record UpdatePhoneDto(
    string? Number, string? CountryCode,
    string? Type, bool? IsPrimary);
```

#### Service Implementations

```csharp
// AddressService.cs
namespace Contract.Application.Services;

public class AddressService : IAddressService
{
    private readonly IAddressRepository _addressRepository;

    public AddressService(IAddressRepository addressRepository)
    {
        _addressRepository = addressRepository;
    }

    public async Task<AddressDto> CreateAsync(CreateAddressDto request)
    {
        var address = new Address
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Street = request.Street,
            City = request.City,
            State = request.State,
            ZipCode = request.ZipCode,
            Country = request.Country,
            Type = Enum.Parse<AddressType>(request.Type),
            IsPrimary = request.IsPrimary,
            CreatedAt = DateTime.UtcNow
        };

        if (address.IsPrimary)
            await _addressRepository.ClearPrimaryAsync(address.UserId);

        await _addressRepository.AddAsync(address);
        await _addressRepository.SaveChangesAsync();

        return MapToDto(address);
    }

    public async Task<AddressDto> GetByIdAsync(Guid id)
    {
        var address = await _addressRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Address with ID {id} not found.");
        return MapToDto(address);
    }

    public async Task<IEnumerable<AddressDto>> GetByUserIdAsync(Guid userId)
    {
        var addresses = await _addressRepository.GetByUserIdAsync(userId);
        return addresses.Select(MapToDto);
    }

    public async Task<AddressDto> UpdateAsync(Guid id, UpdateAddressDto request)
    {
        var address = await _addressRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Address with ID {id} not found.");

        address.Street = request.Street ?? address.Street;
        address.City = request.City ?? address.City;
        address.State = request.State ?? address.State;
        address.ZipCode = request.ZipCode ?? address.ZipCode;
        address.Country = request.Country ?? address.Country;
        if (request.Type is not null)
            address.Type = Enum.Parse<AddressType>(request.Type);
        if (request.IsPrimary.HasValue && request.IsPrimary.Value)
            await _addressRepository.ClearPrimaryAsync(address.UserId);
        address.IsPrimary = request.IsPrimary ?? address.IsPrimary;
        address.UpdatedAt = DateTime.UtcNow;

        _addressRepository.Update(address);
        await _addressRepository.SaveChangesAsync();

        return MapToDto(address);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var address = await _addressRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Address with ID {id} not found.");

        _addressRepository.Remove(address);
        await _addressRepository.SaveChangesAsync();

        return true;
    }

    private static AddressDto MapToDto(Address a) => new(
        a.Id, a.UserId, a.Street, a.City, a.State,
        a.ZipCode, a.Country, a.Type.ToString(), a.IsPrimary);
}
```

```csharp
// PhoneService.cs
namespace Contract.Application.Services;

public class PhoneService : IPhoneService
{
    private readonly IPhoneRepository _phoneRepository;

    public PhoneService(IPhoneRepository phoneRepository)
    {
        _phoneRepository = phoneRepository;
    }

    public async Task<PhoneDto> CreateAsync(CreatePhoneDto request)
    {
        var phone = new Phone
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Number = request.Number,
            CountryCode = request.CountryCode,
            Type = Enum.Parse<PhoneType>(request.Type),
            IsPrimary = request.IsPrimary,
            CreatedAt = DateTime.UtcNow
        };

        if (phone.IsPrimary)
            await _phoneRepository.ClearPrimaryAsync(phone.UserId);

        await _phoneRepository.AddAsync(phone);
        await _phoneRepository.SaveChangesAsync();

        return MapToDto(phone);
    }

    public async Task<PhoneDto> GetByIdAsync(Guid id)
    {
        var phone = await _phoneRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Phone with ID {id} not found.");
        return MapToDto(phone);
    }

    public async Task<IEnumerable<PhoneDto>> GetByUserIdAsync(Guid userId)
    {
        var phones = await _phoneRepository.GetByUserIdAsync(userId);
        return phones.Select(MapToDto);
    }

    public async Task<PhoneDto> UpdateAsync(Guid id, UpdatePhoneDto request)
    {
        var phone = await _phoneRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Phone with ID {id} not found.");

        phone.Number = request.Number ?? phone.Number;
        phone.CountryCode = request.CountryCode ?? phone.CountryCode;
        if (request.Type is not null)
            phone.Type = Enum.Parse<PhoneType>(request.Type);
        if (request.IsPrimary.HasValue && request.IsPrimary.Value)
            await _phoneRepository.ClearPrimaryAsync(phone.UserId);
        phone.IsPrimary = request.IsPrimary ?? phone.IsPrimary;
        phone.UpdatedAt = DateTime.UtcNow;

        _phoneRepository.Update(phone);
        await _phoneRepository.SaveChangesAsync();

        return MapToDto(phone);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var phone = await _phoneRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Phone with ID {id} not found.");

        _phoneRepository.Remove(phone);
        await _phoneRepository.SaveChangesAsync();

        return true;
    }

    private static PhoneDto MapToDto(Phone p) => new(
        p.Id, p.UserId, p.Number, p.CountryCode,
        p.Type.ToString(), p.IsPrimary);
}
```

#### Controllers

```csharp
// AddressController.cs
namespace Contract.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AddressController : ControllerBase
{
    private readonly IAddressService _addressService;

    public AddressController(IAddressService addressService)
    {
        _addressService = addressService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AddressDto>), 201)]
    public async Task<IActionResult> Create([FromBody] CreateAddressDto request)
    {
        var result = await _addressService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<AddressDto>.Success(result, "Address created."));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AddressDto>), 200)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _addressService.GetByIdAsync(id);
        return Ok(ApiResponse<AddressDto>.Success(result));
    }

    [HttpGet("user/{userId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<AddressDto>>), 200)]
    public async Task<IActionResult> GetByUserId(Guid userId)
    {
        var result = await _addressService.GetByUserIdAsync(userId);
        return Ok(ApiResponse<IEnumerable<AddressDto>>.Success(result));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AddressDto>), 200)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAddressDto request)
    {
        var result = await _addressService.UpdateAsync(id, request);
        return Ok(ApiResponse<AddressDto>.Success(result, "Address updated."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _addressService.DeleteAsync(id);
        return Ok(ApiResponse<bool>.Success(result, "Address deleted."));
    }
}
```

```csharp
// PhoneController.cs
namespace Contract.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PhoneController : ControllerBase
{
    private readonly IPhoneService _phoneService;

    public PhoneController(IPhoneService phoneService)
    {
        _phoneService = phoneService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<PhoneDto>), 201)]
    public async Task<IActionResult> Create([FromBody] CreatePhoneDto request)
    {
        var result = await _phoneService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<PhoneDto>.Success(result, "Phone created."));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PhoneDto>), 200)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _phoneService.GetByIdAsync(id);
        return Ok(ApiResponse<PhoneDto>.Success(result));
    }

    [HttpGet("user/{userId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PhoneDto>>), 200)]
    public async Task<IActionResult> GetByUserId(Guid userId)
    {
        var result = await _phoneService.GetByUserIdAsync(userId);
        return Ok(ApiResponse<IEnumerable<PhoneDto>>.Success(result));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PhoneDto>), 200)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePhoneDto request)
    {
        var result = await _phoneService.UpdateAsync(id, request);
        return Ok(ApiResponse<PhoneDto>.Success(result, "Phone updated."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _phoneService.DeleteAsync(id);
        return Ok(ApiResponse<bool>.Success(result, "Phone deleted."));
    }
}
```

---

## Building Blocks

### BuildingBlocks.Common

#### Base Entity Models

```csharp
// BaseEntity.cs
namespace BuildingBlocks.Common.Models;

public abstract class BaseEntity
{
    public Guid Id { get; set; }
}

// AuditableEntity.cs
namespace BuildingBlocks.Common.Models;

public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}

// ApiResponse.cs
namespace BuildingBlocks.Common.Models;

public class ApiResponse<T>
{
    public bool IsSuccess { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public IEnumerable<string>? Errors { get; set; }

    public static ApiResponse<T> Success(T data, string? message = null) => new()
    {
        IsSuccess = true,
        Message = message,
        Data = data
    };

    public static ApiResponse<T> Failure(string message, IEnumerable<string>? errors = null) => new()
    {
        IsSuccess = false,
        Message = message,
        Errors = errors
    };
}

// PaginatedResult.cs
namespace BuildingBlocks.Common.Models;

public class PaginatedResult<T>
{
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}
```

#### Repository Interface

```csharp
// IRepository.cs
namespace BuildingBlocks.Common.Interfaces;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task SaveChangesAsync();
}
```

#### Exception Classes

```csharp
// NotFoundException.cs
namespace BuildingBlocks.Common.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

// BadRequestException.cs
namespace BuildingBlocks.Common.Exceptions;

public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message) { }
}

// UnauthorizedException.cs
namespace BuildingBlocks.Common.Exceptions;

public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}
```

#### Global Exception Middleware

```csharp
// ExceptionHandlingMiddleware.cs
namespace BuildingBlocks.Common.Middleware;

using System.Net;
using System.Text.Json;
using BuildingBlocks.Common.Exceptions;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = exception switch
        {
            NotFoundException => HttpStatusCode.NotFound,
            BadRequestException => HttpStatusCode.BadRequest,
            UnauthorizedException => HttpStatusCode.Unauthorized,
            _ => HttpStatusCode.InternalServerError
        };

        var response = ApiResponse<object>.Failure(
            exception.Message,
            new[] { exception.GetType().Name });

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
```

### BuildingBlocks.Authentication

#### Password Service — PasswordHash/PasswordSalt Implementation

```csharp
// IPasswordService.cs
namespace BuildingBlocks.Authentication.Services;

public interface IPasswordService
{
    void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt);
    bool VerifyPasswordHash(string password, byte[] passwordHash, byte[] passwordSalt);
}

// PasswordService.cs
namespace BuildingBlocks.Authentication.Services;

using System.Security.Cryptography;
using System.Text;

public class PasswordService : IPasswordService
{
    public void CreatePasswordHash(
        string password,
        out byte[] passwordHash,
        out byte[] passwordSalt)
    {
        using var hmac = new HMACSHA512();
        passwordSalt = hmac.Key;
        passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
    }

    public bool VerifyPasswordHash(
        string password,
        byte[] passwordHash,
        byte[] passwordSalt)
    {
        using var hmac = new HMACSHA512(passwordSalt);
        var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return computedHash.SequenceEqual(passwordHash);
    }
}
```

#### JWT Token Handler

```csharp
// JwtTokenHandler.cs
namespace BuildingBlocks.Authentication.Handlers;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Authentication.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

public class JwtTokenHandler
{
    private readonly JwtSettings _jwtSettings;

    public JwtTokenHandler(IOptions<JwtSettings> jwtSettings)
    {
        _jwtSettings = jwtSettings.Value;
    }

    public TokenResponse GenerateToken(dynamic user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiration = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: expiration,
            signingCredentials: credentials);

        return new TokenResponse(
            Token: new JwtSecurityTokenHandler().WriteToken(token),
            RefreshToken: GenerateRefreshToken(),
            Expiration: expiration);
    }

    public bool ValidateToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);

        try
        {
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out _);

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }
}
```

#### JWT Settings Model

```csharp
// JwtSettings.cs
namespace BuildingBlocks.Authentication.Models;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationInMinutes { get; set; } = 60;
}

// TokenResponse.cs
namespace BuildingBlocks.Authentication.Models;

public record TokenResponse(
    string Token,
    string RefreshToken,
    DateTime Expiration);
```

#### Auth Extension Methods

```csharp
// AuthenticationExtensions.cs
namespace BuildingBlocks.Authentication.Extensions;

using BuildingBlocks.Authentication.Handlers;
using BuildingBlocks.Authentication.Models;
using BuildingBlocks.Authentication.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("JwtSettings");
        services.Configure<JwtSettings>(jwtSettings);

        services.AddSingleton<JwtTokenHandler>();
        services.AddSingleton<IPasswordService, PasswordService>();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!)),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwtSettings["Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddAuthorization();

        return services;
    }
}
```

---

## API Gateways

### YARP (Yet Another Reverse Proxy)

#### [`Gateway.Yarp/Program.cs`](src/ApiGateways/Gateway.Yarp/Program.cs)

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add YARP reverse proxy
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Add Swagger for gateway documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "API Gateway - YARP", Version = "v1" });
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.MapReverseProxy();

app.Run();
```

#### [`Gateway.Yarp/appsettings.json`](src/ApiGateways/Gateway.Yarp/appsettings.json) — YARP Configuration

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Yarp": "Debug"
    }
  },
  "ReverseProxy": {
    "Routes": {
      "identity-route": {
        "ClusterId": "identity-cluster",
        "Match": {
          "Path": "/api/auth/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/auth/{**catch-all}" }
        ]
      },
      "address-route": {
        "ClusterId": "contract-cluster",
        "Match": {
          "Path": "/api/address/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/address/{**catch-all}" }
        ]
      },
      "phone-route": {
        "ClusterId": "contract-cluster",
        "Match": {
          "Path": "/api/phone/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/phone/{**catch-all}" }
        ]
      }
    },
    "Clusters": {
      "identity-cluster": {
        "Destinations": {
          "identity-api": {
            "Address": "http://localhost:5010"
          }
        }
      },
      "contract-cluster": {
        "Destinations": {
          "contract-api": {
            "Address": "http://localhost:5020"
          }
        }
      }
    }
  }
}
```

#### [`Gateway.Yarp.csproj`](src/ApiGateways/Gateway.Yarp/Gateway.Yarp.csproj)

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Yarp.ReverseProxy" Version="2.1.0" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.18" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="9.0.3" />
  </ItemGroup>
</Project>
```

---

### Ocelot

#### [`Gateway.Ocelot/Program.cs`](src/ApiGateways/Gateway.Ocelot/Program.cs)

```csharp
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Load Ocelot configuration
builder.Configuration.AddJsonFile(
    $"ocelot.{builder.Environment.EnvironmentName}.json",
    optional: true,
    reloadOnChange: true);
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Add Ocelot services
builder.Services.AddOcelot(builder.Configuration);

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "API Gateway - Ocelot", Version = "v1" });
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

await app.UseOcelot();

app.Run();
```

#### [`Gateway.Ocelot/ocelot.json`](src/ApiGateways/Gateway.Ocelot/ocelot.json) — Ocelot Configuration

```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/auth/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5010
        }
      ],
      "UpstreamPathTemplate": "/api/auth/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    },
    {
      "DownstreamPathTemplate": "/api/address/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5020
        }
      ],
      "UpstreamPathTemplate": "/api/address/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    },
    {
      "DownstreamPathTemplate": "/api/phone/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5020
        }
      ],
      "UpstreamPathTemplate": "/api/phone/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://localhost:5200"
  }
}
```

#### [`Gateway.Ocelot.csproj`](src/ApiGateways/Gateway.Ocelot/Gateway.Ocelot.csproj)

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Ocelot" Version="23.4.3" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.18" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="9.0.3" />
  </ItemGroup>
</Project>
```

---

## gRPC Internal Communication

### Identity gRPC Proto — [`identity.proto`](src/Services/Identity/Identity.Grpc/Protos/identity.proto)

```protobuf
syntax = "proto3";

option csharp_namespace = "Identity.Grpc.Protos";
package identity;

service IdentityGrpc {
    rpc ValidateToken (ValidateTokenRequest) returns (ValidateTokenResponse);
    rpc GetUser (GetUserRequest) returns (UserResponse);
    rpc GetUsersByIds (GetUsersByIdsRequest) returns (UsersResponse);
}

message ValidateTokenRequest {
    string token = 1;
}

message ValidateTokenResponse {
    bool is_valid = 1;
    string user_id = 2;
    string email = 3;
    string role = 4;
}

message GetUserRequest {
    string user_id = 1;
}

message GetUsersByIdsRequest {
    repeated string user_ids = 1;
}

message UserResponse {
    string id = 1;
    string username = 2;
    string email = 3;
    string first_name = 4;
    string last_name = 5;
    string role = 6;
    bool is_active = 7;
}

message UsersResponse {
    repeated UserResponse users = 1;
}
```

### Identity gRPC Service — [`IdentityGrpcService.cs`](src/Services/Identity/Identity.Grpc/Services/IdentityGrpcService.cs)

```csharp
namespace Identity.Grpc.Services;

using Grpc.Core;
using Identity.Application.Interfaces;
using Identity.Grpc.Protos;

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
        _logger.LogInformation("gRPC: Validating token");

        var isValid = await _authService.ValidateTokenAsync(request.Token);

        return new ValidateTokenResponse
        {
            IsValid = isValid,
            // Parse claims from token if valid
        };
    }

    public override async Task<UserResponse> GetUser(
        GetUserRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC: Getting user {UserId}", request.UserId);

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
        _logger.LogInformation("gRPC: Getting {Count} users by IDs", request.UserIds.Count);

        var response = new UsersResponse();

        foreach (var userId in request.UserIds)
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

        return response;
    }
}
```

### Contract gRPC Proto — [`contract.proto`](src/Services/Contract/Contract.Grpc/Protos/contract.proto)

```protobuf
syntax = "proto3";

option csharp_namespace = "Contract.Grpc.Protos";
package contract;

service ContractGrpc {
    rpc GetAddressesByUserId (GetByUserIdRequest) returns (AddressesResponse);
    rpc GetPhonesByUserId (GetByUserIdRequest) returns (PhonesResponse);
    rpc GetUserContactInfo (GetByUserIdRequest) returns (UserContactInfoResponse);
}

message GetByUserIdRequest {
    string user_id = 1;
}

message AddressResponse {
    string id = 1;
    string user_id = 2;
    string street = 3;
    string city = 4;
    string state = 5;
    string zip_code = 6;
    string country = 7;
    string type = 8;
    bool is_primary = 9;
}

message AddressesResponse {
    repeated AddressResponse addresses = 1;
}

message PhoneResponse {
    string id = 1;
    string user_id = 2;
    string number = 3;
    string country_code = 4;
    string type = 5;
    bool is_primary = 6;
}

message PhonesResponse {
    repeated PhoneResponse phones = 1;
}

message UserContactInfoResponse {
    repeated AddressResponse addresses = 1;
    repeated PhoneResponse phones = 2;
}
```

### Contract gRPC Services

```csharp
// AddressGrpcService.cs
namespace Contract.Grpc.Services;

using Contract.Application.Interfaces;
using Contract.Grpc.Protos;
using Grpc.Core;

public class AddressGrpcService : ContractGrpc.ContractGrpcBase
{
    private readonly IAddressService _addressService;
    private readonly IPhoneService _phoneService;
    private readonly ILogger<AddressGrpcService> _logger;

    public AddressGrpcService(
        IAddressService addressService,
        IPhoneService phoneService,
        ILogger<AddressGrpcService> logger)
    {
        _addressService = addressService;
        _phoneService = phoneService;
        _logger = logger;
    }

    public override async Task<AddressesResponse> GetAddressesByUserId(
        GetByUserIdRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC: Getting addresses for user {UserId}", request.UserId);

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
        _logger.LogInformation("gRPC: Getting phones for user {UserId}", request.UserId);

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
        _logger.LogInformation("gRPC: Getting full contact info for user {UserId}", request.UserId);

        var addressesResponse = await GetAddressesByUserId(request, context);
        var phonesResponse = await GetPhonesByUserId(request, context);

        return new UserContactInfoResponse
        {
            Addresses = { addressesResponse.Addresses },
            Phones = { phonesResponse.Phones }
        };
    }
}
```

---

## Test Projects

### Identity Unit Tests — [`AuthServiceTests.cs`](tests/Identity.UnitTests/Services/AuthServiceTests.cs)

```csharp
namespace Identity.UnitTests.Services;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Application.Services;
using Identity.Domain.Entities;
using BuildingBlocks.Authentication.Handlers;
using BuildingBlocks.Authentication.Models;
using BuildingBlocks.Authentication.Services;
using BuildingBlocks.Common.Exceptions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IPasswordService> _passwordServiceMock;
    private readonly JwtTokenHandler _jwtTokenHandler;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
        _passwordServiceMock = new Mock<IPasswordService>();

        var jwtSettings = Options.Create(new JwtSettings
        {
            SecretKey = "SuperSecretKey12345678901234567890",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpirationInMinutes = 60
        });
        _jwtTokenHandler = new JwtTokenHandler(jwtSettings);

        _authService = new AuthService(
            _userRepoMock.Object,
            _passwordServiceMock.Object,
            _jwtTokenHandler);
    }

    [Fact]
    public async Task RegisterAsync_WithValidRequest_ReturnsLoginResponse()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "testuser", "test@example.com", "Password123!",
            "Password123!", "John", "Doe");

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);

        _passwordServiceMock.Setup(p => p.CreatePasswordHash(
            request.Password, out It.Ref<byte[]>.IsAny, out It.Ref<byte[]>.IsAny));

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.Token);
        Assert.Equal("test@example.com", result.User.Email);
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsBadRequest()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "testuser", "existing@example.com", "Password123!",
            "Password123!", "John", "Doe");

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email))
            .ReturnsAsync(new User { Email = request.Email });

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(
            () => _authService.RegisterAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsToken()
    {
        // Arrange
        var passwordHash = new byte[] { 1, 2, 3 };
        var passwordSalt = new byte[] { 4, 5, 6 };

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "John",
            LastName = "Doe",
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            IsActive = true,
            Role = UserRole.User
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("test@example.com"))
            .ReturnsAsync(user);

        _passwordServiceMock.Setup(p => p.VerifyPasswordHash(
            "Password123!", passwordHash, passwordSalt))
            .Returns(true);

        var request = new LoginRequestDto("test@example.com", "Password123!");

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.Token);
        Assert.Equal(user.Email, result.User.Email);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ThrowsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            PasswordHash = new byte[] { 1, 2, 3 },
            PasswordSalt = new byte[] { 4, 5, 6 },
            IsActive = true
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("test@example.com"))
            .ReturnsAsync(user);

        _passwordServiceMock.Setup(p => p.VerifyPasswordHash(
            "WrongPassword", user.PasswordHash, user.PasswordSalt))
            .Returns(false);

        var request = new LoginRequestDto("test@example.com", "WrongPassword");

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task GetUserByIdAsync_WithNonExistentId_ThrowsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userRepoMock.Setup(r => r.GetByIdAsync(userId))
            .ReturnsAsync((User?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _authService.GetUserByIdAsync(userId));
    }
}
```

### Password Helper Tests — [`PasswordHelperTests.cs`](tests/Identity.UnitTests/Helpers/PasswordHelperTests.cs)

```csharp
namespace Identity.UnitTests.Helpers;

using BuildingBlocks.Authentication.Services;
using Xunit;

public class PasswordHelperTests
{
    private readonly PasswordService _passwordService = new();

    [Fact]
    public void CreatePasswordHash_GeneratesNonEmptyHashAndSalt()
    {
        // Act
        _passwordService.CreatePasswordHash("TestPassword123",
            out byte[] hash, out byte[] salt);

        // Assert
        Assert.NotEmpty(hash);
        Assert.NotEmpty(salt);
    }

    [Fact]
    public void VerifyPasswordHash_WithCorrectPassword_ReturnsTrue()
    {
        // Arrange
        _passwordService.CreatePasswordHash("TestPassword123",
            out byte[] hash, out byte[] salt);

        // Act
        var result = _passwordService.VerifyPasswordHash(
            "TestPassword123", hash, salt);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void VerifyPasswordHash_WithIncorrectPassword_ReturnsFalse()
    {
        // Arrange
        _passwordService.CreatePasswordHash("TestPassword123",
            out byte[] hash, out byte[] salt);

        // Act
        var result = _passwordService.VerifyPasswordHash(
            "WrongPassword", hash, salt);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void CreatePasswordHash_DifferentPasswords_ProduceDifferentHashes()
    {
        // Act
        _passwordService.CreatePasswordHash("Password1",
            out byte[] hash1, out byte[] salt1);
        _passwordService.CreatePasswordHash("Password2",
            out byte[] hash2, out byte[] salt2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void CreatePasswordHash_SamePassword_ProducesDifferentSalts()
    {
        // Act
        _passwordService.CreatePasswordHash("SamePassword",
            out byte[] hash1, out byte[] salt1);
        _passwordService.CreatePasswordHash("SamePassword",
            out byte[] hash2, out byte[] salt2);

        // Assert — different salts each time
        Assert.NotEqual(salt1, salt2);
    }
}
```

### Integration Test Factory — [`CustomWebApplicationFactory.cs`](tests/Identity.IntegrationTests/CustomWebApplicationFactory.cs)

```csharp
namespace Identity.IntegrationTests;

using Identity.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<IdentityDbContext>));
            if (descriptor != null)
                services.Remove(descriptor);

            // Add in-memory database for testing
            services.AddDbContext<IdentityDbContext>(options =>
                options.UseInMemoryDatabase("IdentityTestDb"));

            // Ensure database is created
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
```

### Contract Unit Tests — [`AddressServiceTests.cs`](tests/Contract.UnitTests/Services/AddressServiceTests.cs)

```csharp
namespace Contract.UnitTests.Services;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using Contract.Application.Services;
using Contract.Domain.Entities;
using Contract.Domain.Enums;
using BuildingBlocks.Common.Exceptions;
using Moq;
using Xunit;

public class AddressServiceTests
{
    private readonly Mock<IAddressRepository> _addressRepoMock;
    private readonly AddressService _addressService;

    public AddressServiceTests()
    {
        _addressRepoMock = new Mock<IAddressRepository>();
        _addressService = new AddressService(_addressRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidData_ReturnsAddressDto()
    {
        // Arrange
        var request = new CreateAddressDto(
            Guid.NewGuid(), "123 Main St", "Springfield",
            "IL", "62701", "USA", "Home", true);

        _addressRepoMock.Setup(r => r.ClearPrimaryAsync(request.UserId))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _addressService.CreateAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.Street, result.Street);
        Assert.Equal(request.City, result.City);
        _addressRepoMock.Verify(r => r.AddAsync(It.IsAny<Address>()), Times.Once);
        _addressRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _addressRepoMock.Setup(r => r.GetByIdAsync(id))
            .ReturnsAsync((Address?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _addressService.GetByIdAsync(id));
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsAddresses()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var addresses = new List<Address>
        {
            new() { Id = Guid.NewGuid(), UserId = userId, Street = "123 Main",
                     City = "Springfield", State = "IL", ZipCode = "62701",
                     Country = "USA", Type = AddressType.Home },
            new() { Id = Guid.NewGuid(), UserId = userId, Street = "456 Oak",
                     City = "Chicago", State = "IL", ZipCode = "60601",
                     Country = "USA", Type = AddressType.Work }
        };

        _addressRepoMock.Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(addresses);

        // Act
        var result = await _addressService.GetByUserIdAsync(userId);

        // Assert
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task DeleteAsync_WithExistingId_ReturnsTrue()
    {
        // Arrange
        var address = new Address
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Street = "123 Main"
        };

        _addressRepoMock.Setup(r => r.GetByIdAsync(address.Id))
            .ReturnsAsync(address);

        // Act
        var result = await _addressService.DeleteAsync(address.Id);

        // Assert
        Assert.True(result);
        _addressRepoMock.Verify(r => r.Remove(address), Times.Once);
        _addressRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}
```

---

## VS Code Configuration

### Updated [`launch.json`](.vscode/launch.json)

```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "UI: Launch via Chrome",
      "type": "chrome",
      "request": "launch",
      "url": "http://localhost:4200",
      "webRoot": "${workspaceFolder}/ui",
      "preLaunchTask": "serve ui"
    },
    {
      "name": "UI: Attach via Chrome",
      "type": "chrome",
      "request": "attach",
      "port": 9222,
      "webRoot": "${workspaceFolder}/ui"
    },
    {
      "name": "Identity: Launch REST API",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build identity-api",
      "program": "${workspaceFolder}/src/Services/Identity/Identity.Api/bin/Debug/net8.0/Identity.Api.dll",
      "args": [],
      "cwd": "${workspaceFolder}/src/Services/Identity/Identity.Api",
      "stopAtEntry": false,
      "serverReadyAction": {
        "action": "openExternally",
        "pattern": "\\bNow listening on:\\s+(https?://\\S+)"
      },
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": "http://localhost:5010"
      }
    },
    {
      "name": "Identity: Launch gRPC",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build identity-grpc",
      "program": "${workspaceFolder}/src/Services/Identity/Identity.Grpc/bin/Debug/net8.0/Identity.Grpc.dll",
      "args": [],
      "cwd": "${workspaceFolder}/src/Services/Identity/Identity.Grpc",
      "stopAtEntry": false,
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": "http://localhost:5011"
      }
    },
    {
      "name": "Contract: Launch REST API",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build contract-api",
      "program": "${workspaceFolder}/src/Services/Contract/Contract.Api/bin/Debug/net8.0/Contract.Api.dll",
      "args": [],
      "cwd": "${workspaceFolder}/src/Services/Contract/Contract.Api",
      "stopAtEntry": false,
      "serverReadyAction": {
        "action": "openExternally",
        "pattern": "\\bNow listening on:\\s+(https?://\\S+)"
      },
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": "http://localhost:5020"
      }
    },
    {
      "name": "Contract: Launch gRPC",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build contract-grpc",
      "program": "${workspaceFolder}/src/Services/Contract/Contract.Grpc/bin/Debug/net8.0/Contract.Grpc.dll",
      "args": [],
      "cwd": "${workspaceFolder}/src/Services/Contract/Contract.Grpc",
      "stopAtEntry": false,
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": "http://localhost:5021"
      }
    },
    {
      "name": "Gateway: Launch YARP",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build gateway-yarp",
      "program": "${workspaceFolder}/src/ApiGateways/Gateway.Yarp/bin/Debug/net8.0/Gateway.Yarp.dll",
      "args": [],
      "cwd": "${workspaceFolder}/src/ApiGateways/Gateway.Yarp",
      "stopAtEntry": false,
      "serverReadyAction": {
        "action": "openExternally",
        "pattern": "\\bNow listening on:\\s+(https?://\\S+)"
      },
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": "http://localhost:5100"
      }
    },
    {
      "name": "Gateway: Launch Ocelot",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build gateway-ocelot",
      "program": "${workspaceFolder}/src/ApiGateways/Gateway.Ocelot/bin/Debug/net8.0/Gateway.Ocelot.dll",
      "args": [],
      "cwd": "${workspaceFolder}/src/ApiGateways/Gateway.Ocelot",
      "stopAtEntry": false,
      "serverReadyAction": {
        "action": "openExternally",
        "pattern": "\\bNow listening on:\\s+(https?://\\S+)"
      },
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": "http://localhost:5200"
      }
    }
  ],
  "compounds": [
    {
      "name": "All Services with YARP",
      "configurations": [
        "Identity: Launch REST API",
        "Identity: Launch gRPC",
        "Contract: Launch REST API",
        "Contract: Launch gRPC",
        "Gateway: Launch YARP",
        "UI: Launch via Chrome"
      ]
    },
    {
      "name": "All Services with Ocelot",
      "configurations": [
        "Identity: Launch REST API",
        "Identity: Launch gRPC",
        "Contract: Launch REST API",
        "Contract: Launch gRPC",
        "Gateway: Launch Ocelot",
        "UI: Launch via Chrome"
      ]
    },
    {
      "name": "Backend Only - REST APIs",
      "configurations": [
        "Identity: Launch REST API",
        "Contract: Launch REST API"
      ]
    },
    {
      "name": "Backend Only - gRPC Services",
      "configurations": [
        "Identity: Launch gRPC",
        "Contract: Launch gRPC"
      ]
    }
  ]
}
```

### Updated [`tasks.json`](.vscode/tasks.json)

```json
{
  "version": "2.0.0",
  "tasks": [
    {
      "label": "build identity-api",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/src/Services/Identity/Identity.Api/Identity.Api.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build identity-grpc",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/src/Services/Identity/Identity.Grpc/Identity.Grpc.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build contract-api",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/src/Services/Contract/Contract.Api/Contract.Api.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build contract-grpc",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/src/Services/Contract/Contract.Grpc/Contract.Grpc.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build gateway-yarp",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/src/ApiGateways/Gateway.Yarp/Gateway.Yarp.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build gateway-ocelot",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/src/ApiGateways/Gateway.Ocelot/Gateway.Ocelot.csproj",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile"
    },
    {
      "label": "build all",
      "command": "dotnet",
      "type": "process",
      "args": [
        "build",
        "${workspaceFolder}/crud-app.sln",
        "/property:GenerateFullPaths=true",
        "/consoleloggerparameters:NoSummary"
      ],
      "problemMatcher": "$msCompile",
      "group": {
        "kind": "build",
        "isDefault": true
      }
    },
    {
      "label": "build ui",
      "type": "npm",
      "script": "build",
      "path": "ui",
      "problemMatcher": ["$tsc"],
      "group": "build"
    },
    {
      "label": "serve ui",
      "type": "npm",
      "script": "start",
      "path": "ui",
      "isBackground": true,
      "problemMatcher": {
        "owner": "typescript",
        "pattern": "$tsc",
        "background": {
          "activeOnStart": true,
          "beginsPattern": {
            "regexp": "(Compiling|Generating browser application bundles)..."
          },
          "endsPattern": {
            "regexp": "Application bundle generation complete\\."
          }
        }
      },
      "presentation": {
        "reveal": "always",
        "group": "watch"
      }
    },
    {
      "label": "watch identity-api",
      "command": "dotnet",
      "type": "process",
      "args": [
        "watch", "run",
        "--project",
        "${workspaceFolder}/src/Services/Identity/Identity.Api/Identity.Api.csproj"
      ],
      "problemMatcher": "$msCompile",
      "isBackground": true,
      "presentation": { "group": "watch" }
    },
    {
      "label": "watch contract-api",
      "command": "dotnet",
      "type": "process",
      "args": [
        "watch", "run",
        "--project",
        "${workspaceFolder}/src/Services/Contract/Contract.Api/Contract.Api.csproj"
      ],
      "problemMatcher": "$msCompile",
      "isBackground": true,
      "presentation": { "group": "watch" }
    },
    {
      "label": "test all",
      "command": "dotnet",
      "type": "process",
      "args": ["test", "${workspaceFolder}/crud-app.sln"],
      "group": {
        "kind": "test",
        "isDefault": true
      },
      "problemMatcher": "$msCompile"
    },
    {
      "label": "test identity",
      "command": "dotnet",
      "type": "process",
      "args": [
        "test",
        "${workspaceFolder}/tests/Identity.UnitTests/Identity.UnitTests.csproj"
      ],
      "group": "test",
      "problemMatcher": "$msCompile"
    },
    {
      "label": "test contract",
      "command": "dotnet",
      "type": "process",
      "args": [
        "test",
        "${workspaceFolder}/tests/Contract.UnitTests/Contract.UnitTests.csproj"
      ],
      "group": "test",
      "problemMatcher": "$msCompile"
    },
    {
      "label": "test ui",
      "type": "npm",
      "script": "test",
      "path": "ui",
      "group": "test",
      "problemMatcher": ["$tsc"]
    }
  ]
}
```

---

## Database Schema

All tables in **CrudBlogDb** on SQL Server `localhost,1433`:

```sql
-- Identity Service Tables
CREATE TABLE dbo.Users (
    Id              UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Username        NVARCHAR(100)    NOT NULL UNIQUE,
    Email           NVARCHAR(256)    NOT NULL UNIQUE,
    FirstName       NVARCHAR(100)    NOT NULL,
    LastName        NVARCHAR(100)    NOT NULL,
    PasswordHash    VARBINARY(MAX)   NOT NULL,
    PasswordSalt    VARBINARY(MAX)   NOT NULL,
    Role            INT              NOT NULL DEFAULT 0,
    IsActive        BIT              NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2        NULL,
    CreatedBy       NVARCHAR(256)    NULL,
    UpdatedBy       NVARCHAR(256)    NULL
);

-- Contract Service Tables
CREATE TABLE dbo.Addresses (
    Id              UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId          UNIQUEIDENTIFIER NOT NULL,
    Street          NVARCHAR(500)    NOT NULL,
    City            NVARCHAR(200)    NOT NULL,
    State           NVARCHAR(100)    NOT NULL,
    ZipCode         NVARCHAR(20)     NOT NULL,
    Country         NVARCHAR(100)    NOT NULL,
    Type            INT              NOT NULL DEFAULT 0,
    IsPrimary       BIT              NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2        NULL,
    CreatedBy       NVARCHAR(256)    NULL,
    UpdatedBy       NVARCHAR(256)    NULL
);

CREATE TABLE dbo.Phones (
    Id              UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId          UNIQUEIDENTIFIER NOT NULL,
    Number          NVARCHAR(50)     NOT NULL,
    CountryCode     NVARCHAR(10)     NOT NULL DEFAULT '+1',
    Type            INT              NOT NULL DEFAULT 0,
    IsPrimary       BIT              NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2        NULL,
    CreatedBy       NVARCHAR(256)    NULL,
    UpdatedBy       NVARCHAR(256)    NULL
);

-- Indexes
CREATE INDEX IX_Users_Email ON dbo.Users(Email);
CREATE INDEX IX_Addresses_UserId ON dbo.Addresses(UserId);
CREATE INDEX IX_Phones_UserId ON dbo.Phones(UserId);
```

---

## Implementation Details

### Port Assignments

| Service | Protocol | Port | Purpose |
|---------|----------|------|---------|
| Identity.Api | HTTP/REST | 5010 | External user auth endpoints |
| Identity.Grpc | HTTP/2 gRPC | 5011 | Internal user validation |
| Contract.Api | HTTP/REST | 5020 | External address/phone endpoints |
| Contract.Grpc | HTTP/2 gRPC | 5021 | Internal contact info queries |
| Gateway.Yarp | HTTP | 5100 | YARP reverse proxy gateway |
| Gateway.Ocelot | HTTP | 5200 | Ocelot API gateway |
| Angular UI | HTTP | 4200 | Frontend dev server |
| SQL Server | TCP | 1433 | Database |

### NuGet Packages Required

| Package | Version | Used By |
|---------|---------|---------|
| `Microsoft.EntityFrameworkCore.SqlServer` | 8.0.* | Infrastructure projects |
| `Microsoft.EntityFrameworkCore.InMemory` | 8.0.* | Test projects |
| `Microsoft.EntityFrameworkCore.Tools` | 8.0.* | Infrastructure projects |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 8.0.* | API projects, Auth building block |
| `System.IdentityModel.Tokens.Jwt` | 7.* | Auth building block |
| `FluentValidation.AspNetCore` | 11.* | Application projects |
| `AutoMapper` | 13.* | Application projects |
| `Swashbuckle.AspNetCore` | 9.0.3 | API projects |
| `Grpc.AspNetCore` | 2.57.0 | gRPC projects |
| `Google.Protobuf` | 3.* | gRPC projects |
| `Grpc.Tools` | 2.* | gRPC projects |
| `Grpc.Net.Client` | 2.* | API projects needing gRPC client |
| `Yarp.ReverseProxy` | 2.1.0 | Gateway.Yarp |
| `Ocelot` | 23.4.3 | Gateway.Ocelot |
| `xunit` | 2.* | Test projects |
| `Moq` | 4.* | Test projects |
| `Microsoft.AspNetCore.Mvc.Testing` | 8.0.* | Integration test projects |
| `FluentAssertions` | 6.* | Test projects |

### Identity.Api Program.cs — Complete Bootstrap

```csharp
// src/Services/Identity/Identity.Api/Program.cs
using BuildingBlocks.Authentication.Extensions;
using BuildingBlocks.Common.Middleware;
using Identity.Application.Interfaces;
using Identity.Application.Services;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Authentication & Authorization
builder.Services.AddJwtAuthentication(builder.Configuration);

// Application Services
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Identity API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Description = "JWT Authorization header using Bearer scheme",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Make Program accessible for integration tests
public partial class Program { }
```

### Contract.Api Program.cs — Complete Bootstrap

```csharp
// src/Services/Contract/Contract.Api/Program.cs
using BuildingBlocks.Authentication.Extensions;
using BuildingBlocks.Common.Middleware;
using Contract.Application.Interfaces;
using Contract.Application.Services;
using Contract.Infrastructure.Data;
using Contract.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<ContractDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

// Application Services
builder.Services.AddScoped<IAddressRepository, AddressRepository>();
builder.Services.AddScoped<IPhoneRepository, PhoneRepository>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IPhoneService, PhoneService>();

// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Contract API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Description = "JWT Authorization header using Bearer scheme",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
```

### Identity.Grpc Program.cs

```csharp
// src/Services/Identity/Identity.Grpc/Program.cs
using Identity.Application.Interfaces;
using Identity.Application.Services;
using Identity.Grpc.Services;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Repositories;
using BuildingBlocks.Authentication.Handlers;
using BuildingBlocks.Authentication.Models;
using BuildingBlocks.Authentication.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));
builder.Services.AddSingleton<JwtTokenHandler>();
builder.Services.AddSingleton<IPasswordService, PasswordService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<IdentityGrpcService>();
app.MapGet("/", () => "Identity gRPC service is running. Use a gRPC client.");

app.Run();
```

### Contract.Grpc Program.cs

```csharp
// src/Services/Contract/Contract.Grpc/Program.cs
using Contract.Application.Interfaces;
using Contract.Application.Services;
using Contract.Grpc.Services;
using Contract.Infrastructure.Data;
using Contract.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ContractDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IAddressRepository, AddressRepository>();
builder.Services.AddScoped<IPhoneRepository, PhoneRepository>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IPhoneService, PhoneService>();

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<AddressGrpcService>();
app.MapGet("/", () => "Contract gRPC service is running. Use a gRPC client.");

app.Run();
```

### Infrastructure — DbContexts

```csharp
// IdentityDbContext.cs
namespace Identity.Infrastructure.Data;

using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Username).IsUnique();
            entity.Property(e => e.Email).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Username).HasMaxLength(100).IsRequired();
            entity.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.LastName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.PasswordSalt).IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }
}

// ContractDbContext.cs
namespace Contract.Infrastructure.Data;

using Contract.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class ContractDbContext : DbContext
{
    public ContractDbContext(DbContextOptions<ContractDbContext> options) : base(options) { }

    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Phone> Phones => Set<Phone>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("Addresses");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.Property(e => e.Street).HasMaxLength(500).IsRequired();
            entity.Property(e => e.City).HasMaxLength(200).IsRequired();
            entity.Property(e => e.State).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ZipCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Country).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<Phone>(entity =>
        {
            entity.ToTable("Phones");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.Property(e => e.Number).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CountryCode).HasMaxLength(10).IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }
}
```

### Infrastructure — Repositories

```csharp
// UserRepository.cs
namespace Identity.Infrastructure.Repositories;

using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class UserRepository : IUserRepository
{
    private readonly IdentityDbContext _context;

    public UserRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id)
        => await _context.Users.FindAsync(id);

    public async Task<User?> GetByEmailAsync(string email)
        => await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

    public async Task<IEnumerable<User>> GetAllAsync()
        => await _context.Users.Where(u => u.IsActive).ToListAsync();

    public async Task AddAsync(User entity)
        => await _context.Users.AddAsync(entity);

    public void Update(User entity)
        => _context.Users.Update(entity);

    public void Remove(User entity)
        => _context.Users.Remove(entity);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}

// AddressRepository.cs
namespace Contract.Infrastructure.Repositories;

using Contract.Application.Interfaces;
using Contract.Domain.Entities;
using Contract.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class AddressRepository : IAddressRepository
{
    private readonly ContractDbContext _context;

    public AddressRepository(ContractDbContext context)
    {
        _context = context;
    }

    public async Task<Address?> GetByIdAsync(Guid id)
        => await _context.Addresses.FindAsync(id);

    public async Task<IEnumerable<Address>> GetAllAsync()
        => await _context.Addresses.ToListAsync();

    public async Task<IEnumerable<Address>> GetByUserIdAsync(Guid userId)
        => await _context.Addresses.Where(a => a.UserId == userId).ToListAsync();

    public async Task ClearPrimaryAsync(Guid userId)
    {
        var addresses = await _context.Addresses
            .Where(a => a.UserId == userId && a.IsPrimary)
            .ToListAsync();

        foreach (var addr in addresses)
            addr.IsPrimary = false;
    }

    public async Task AddAsync(Address entity)
        => await _context.Addresses.AddAsync(entity);

    public void Update(Address entity)
        => _context.Addresses.Update(entity);

    public void Remove(Address entity)
        => _context.Addresses.Remove(entity);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}

// PhoneRepository.cs
namespace Contract.Infrastructure.Repositories;

using Contract.Application.Interfaces;
using Contract.Domain.Entities;
using Contract.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class PhoneRepository : IPhoneRepository
{
    private readonly ContractDbContext _context;

    public PhoneRepository(ContractDbContext context)
    {
        _context = context;
    }

    public async Task<Phone?> GetByIdAsync(Guid id)
        => await _context.Phones.FindAsync(id);

    public async Task<IEnumerable<Phone>> GetAllAsync()
        => await _context.Phones.ToListAsync();

    public async Task<IEnumerable<Phone>> GetByUserIdAsync(Guid userId)
        => await _context.Phones.Where(p => p.UserId == userId).ToListAsync();

    public async Task ClearPrimaryAsync(Guid userId)
    {
        var phones = await _context.Phones
            .Where(p => p.UserId == userId && p.IsPrimary)
            .ToListAsync();

        foreach (var phone in phones)
            phone.IsPrimary = false;
    }

    public async Task AddAsync(Phone entity)
        => await _context.Phones.AddAsync(entity);

    public void Update(Phone entity)
        => _context.Phones.Update(entity);

    public void Remove(Phone entity)
        => _context.Phones.Remove(entity);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}
```

### Service-level appsettings.json Template

Used by both Identity.Api and Contract.Api:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=CrudBlogDb;User Id=sa;Password=jajnav5@;TrustServerCertificate=true;"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKey12345678901234567890!",
    "Issuer": "CrudBlogApp",
    "Audience": "CrudBlogAppUsers",
    "ExpirationInMinutes": 60
  }
}
```

### Solution File Structure

The updated [`crud-app.sln`](crud-app.sln) will include these projects organized in solution folders:

```
SolutionFolder: src/BuildingBlocks
  - BuildingBlocks.Common
  - BuildingBlocks.Authentication

SolutionFolder: src/Services/Identity
  - Identity.Domain
  - Identity.Application
  - Identity.Infrastructure
  - Identity.Api
  - Identity.Grpc

SolutionFolder: src/Services/Contract
  - Contract.Domain
  - Contract.Application
  - Contract.Infrastructure
  - Contract.Api
  - Contract.Grpc

SolutionFolder: src/ApiGateways
  - Gateway.Yarp
  - Gateway.Ocelot

SolutionFolder: tests
  - Identity.UnitTests
  - Identity.IntegrationTests
  - Contract.UnitTests
  - Contract.IntegrationTests
```

### Project Reference Chain

```mermaid
graph LR
    subgraph BuildingBlocks
        BC[BuildingBlocks.Common]
        BA[BuildingBlocks.Authentication]
    end

    subgraph Identity Service
        ID[Identity.Domain]
        IA[Identity.Application]
        II[Identity.Infrastructure]
        IAPI[Identity.Api]
        IGRPC[Identity.Grpc]
    end

    subgraph Contract Service
        CD[Contract.Domain]
        CA[Contract.Application]
        CI[Contract.Infrastructure]
        CAPI[Contract.Api]
        CGRPC[Contract.Grpc]
    end

    BA --> BC
    IA --> ID
    IA --> BC
    II --> IA
    II --> ID
    IAPI --> IA
    IAPI --> II
    IAPI --> BA
    IGRPC --> IA
    IGRPC --> II
    CA --> CD
    CA --> BC
    CI --> CA
    CI --> CD
    CAPI --> CA
    CAPI --> CI
    CAPI --> BA
    CGRPC --> CA
    CGRPC --> CI
```

---

## API Gateway Configuration Reference

### Choosing Between YARP and Ocelot

| Feature | YARP | Ocelot |
|---------|------|--------|
| **Maintained by** | Microsoft | Community |
| **Performance** | Higher - built on .NET internals | Good - mature framework |
| **Configuration** | appsettings.json | Separate ocelot.json |
| **Load Balancing** | Built-in | Built-in |
| **Rate Limiting** | Via middleware | Built-in |
| **Auth Forwarding** | Manual setup | Built-in |
| **Service Discovery** | Custom providers | Consul, Eureka built-in |
| **Best for** | High-performance, custom logic | Quick setup, feature-rich |

### Gateway Routing Summary

| External Route | Gateway Target | Downstream Service |
|---------------|---------------|-------------------|
| `GET/POST /api/auth/*` | Identity Cluster | `http://localhost:5010/api/auth/*` |
| `GET/POST/PUT/DELETE /api/address/*` | Contract Cluster | `http://localhost:5020/api/address/*` |
| `GET/POST/PUT/DELETE /api/phone/*` | Contract Cluster | `http://localhost:5020/api/phone/*` |

### DevContainer Port Updates

Add to [`devcontainer.json`](.devcontainer/devcontainer.json) `forwardPorts`:

```json
"forwardPorts": [1433, 4200, 5010, 5011, 5020, 5021, 5100, 5200, 9876]
```

---

_Plan created on February 26, 2026_
