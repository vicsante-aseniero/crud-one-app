# Deep-Dive: gRPC Communication & Project Reference Chain

## 1. gRPC Internal Communication Flow

### Overview

gRPC handles **service-to-service** communication. REST APIs handle **client-facing** requests. When one microservice needs data owned by another, it calls the other's gRPC endpoint instead of making an HTTP/REST call.

```mermaid
sequenceDiagram
    participant Client as Angular UI
    participant GW as API Gateway<br/>Port 5100/5200
    participant CAPI as Contract.Api<br/>Port 5020
    participant IGRPC as Identity.Grpc<br/>Port 5011
    participant IAPI as Identity.Api<br/>Port 5010
    participant CGRPC as Contract.Grpc<br/>Port 5021
    participant DB as CrudBlogDb

    Note over Client,DB: Scenario 1: Contract.Api verifies user via Identity.Grpc
    Client->>GW: POST /api/address - Create address for userId
    GW->>CAPI: Forward request
    CAPI->>IGRPC: gRPC: GetUser - userId - verify user exists
    IGRPC->>DB: SELECT * FROM Users WHERE Id = userId
    DB-->>IGRPC: User record
    IGRPC-->>CAPI: UserResponse - user exists and is active
    CAPI->>DB: INSERT INTO Addresses ...
    DB-->>CAPI: Address created
    CAPI-->>GW: 201 Created - AddressDto
    GW-->>Client: JSON response

    Note over Client,DB: Scenario 2: Identity.Api fetches user contact info via Contract.Grpc
    Client->>GW: GET /api/auth/users/id/profile
    GW->>IAPI: Forward request
    IAPI->>DB: SELECT * FROM Users WHERE Id = id
    DB-->>IAPI: User record
    IAPI->>CGRPC: gRPC: GetUserContactInfo - userId
    CGRPC->>DB: SELECT * FROM Addresses WHERE UserId = id
    CGRPC->>DB: SELECT * FROM Phones WHERE UserId = id
    DB-->>CGRPC: Addresses + Phones
    CGRPC-->>IAPI: UserContactInfoResponse
    IAPI-->>GW: Combined UserProfile with contact info
    GW-->>Client: JSON response
```

### gRPC Proto Contracts

#### Identity gRPC Service Contract

```
File: src/Services/Identity/Identity.Grpc/Protos/identity.proto
Port: 5011
Direction: Called BY Contract.Api when it needs user data
```

| RPC Method | Request | Response | Use Case |
|------------|---------|----------|----------|
| `ValidateToken` | `ValidateTokenRequest` with token string | `ValidateTokenResponse` with is_valid, user_id, email, role | Contract.Api validates JWT token internally |
| `GetUser` | `GetUserRequest` with user_id | `UserResponse` with full user details | Contract.Api verifies user exists before CRUD |
| `GetUsersByIds` | `GetUsersByIdsRequest` with repeated user_ids | `UsersResponse` with list of UserResponse | Batch user lookup for admin views |

#### Contract gRPC Service Contract

```
File: src/Services/Contract/Contract.Grpc/Protos/contract.proto
Port: 5021
Direction: Called BY Identity.Api when it needs contact data
```

| RPC Method | Request | Response | Use Case |
|------------|---------|----------|----------|
| `GetAddressesByUserId` | `GetByUserIdRequest` with user_id | `AddressesResponse` with list of addresses | Identity fetches user addresses |
| `GetPhonesByUserId` | `GetByUserIdRequest` with user_id | `PhonesResponse` with list of phones | Identity fetches user phones |
| `GetUserContactInfo` | `GetByUserIdRequest` with user_id | `UserContactInfoResponse` with addresses + phones | Identity gets full contact profile |

### gRPC Client Integration in API Projects

For the API projects to call the other service's gRPC endpoint, they need a **gRPC client**. Here's how that works:

#### Contract.Api calls Identity.Grpc

```csharp
// In Contract.Api/Program.cs - register gRPC client
builder.Services.AddGrpcClient<IdentityGrpc.IdentityGrpcClient>(options =>
{
    options.Address = new Uri("http://localhost:5011");
});
```

```csharp
// In Contract.Api - service or middleware that validates user
public class UserValidationService
{
    private readonly IdentityGrpc.IdentityGrpcClient _identityClient;

    public UserValidationService(IdentityGrpc.IdentityGrpcClient identityClient)
    {
        _identityClient = identityClient;
    }

    public async Task<bool> UserExistsAsync(Guid userId)
    {
        var response = await _identityClient.GetUserAsync(
            new GetUserRequest { UserId = userId.ToString() });
        return response.IsActive;
    }
}
```

#### Identity.Api calls Contract.Grpc

```csharp
// In Identity.Api/Program.cs - register gRPC client
builder.Services.AddGrpcClient<ContractGrpc.ContractGrpcClient>(options =>
{
    options.Address = new Uri("http://localhost:5021");
});
```

```csharp
// In Identity.Api - extended profile endpoint
public async Task<UserProfileDto> GetUserProfileAsync(Guid userId)
{
    var user = await _userRepository.GetByIdAsync(userId);
    var contactInfo = await _contractClient.GetUserContactInfoAsync(
        new GetByUserIdRequest { UserId = userId.ToString() });

    return new UserProfileDto
    {
        User = MapToDto(user),
        Addresses = contactInfo.Addresses.Select(MapAddress),
        Phones = contactInfo.Phones.Select(MapPhone)
    };
}
```

### Proto File Sharing Strategy

The `.proto` files are defined in each gRPC project, but the **consuming API project** needs them too to generate client stubs. There are two approaches:

**Approach A: Shared Proto via project reference** (recommended for monorepo)
```
Contract.Api.csproj references Identity.Grpc.csproj as a ProjectReference
  → Gets access to generated client stubs
```

**Approach B: Copy protos to a shared location**
```
src/Protos/
  ├── identity.proto  ← Shared
  └── contract.proto  ← Shared
```

We use **Approach A** since this is a monorepo - each API project references the other service's gRPC project to get the generated client code.

### Communication Matrix

```mermaid
graph TB
    subgraph External - REST - Port 5010
        IAPI[Identity.Api]
    end

    subgraph External - REST - Port 5020
        CAPI[Contract.Api]
    end

    subgraph Internal - gRPC - Port 5011
        IGRPC[Identity.Grpc]
    end

    subgraph Internal - gRPC - Port 5021
        CGRPC[Contract.Grpc]
    end

    CAPI -->|gRPC Client Call<br/>GetUser, ValidateToken| IGRPC
    IAPI -->|gRPC Client Call<br/>GetUserContactInfo| CGRPC

    IAPI -.->|Shared DB| DB[(CrudBlogDb)]
    CAPI -.->|Shared DB| DB
    IGRPC -.->|Shared DB| DB
    CGRPC -.->|Shared DB| DB
```

### Key Design Decisions

| Decision | Choice | Rationale |
|----------|--------|-----------|
| **gRPC for internal** | HTTP/2 binary proto | Faster serialization, type-safe contracts, streaming support |
| **REST for external** | JSON over HTTP/1.1 | Browser-compatible, Swagger docs, universally understood |
| **Unary RPCs only** | No streaming initially | CRUD operations are request-response; streaming can be added later |
| **Proto-first** | .proto files define contract | Strong typing, auto-generated code, language-agnostic contracts |
| **No message broker** | Direct gRPC calls | Simpler for synchronous queries; can add RabbitMQ/Kafka later for async events |

---

## 2. Project Reference Chain - All 18 Projects

### Dependency Graph

```mermaid
graph TD
    subgraph BuildingBlocks
        BC[BuildingBlocks.Common<br/>classlib]
        BA[BuildingBlocks.Authentication<br/>classlib]
    end

    subgraph Identity Service
        ID[Identity.Domain<br/>classlib]
        IA[Identity.Application<br/>classlib]
        II[Identity.Infrastructure<br/>classlib]
        IAPI[Identity.Api<br/>web]
        IGRPC[Identity.Grpc<br/>web]
    end

    subgraph Contract Service
        CD[Contract.Domain<br/>classlib]
        CA[Contract.Application<br/>classlib]
        CI[Contract.Infrastructure<br/>classlib]
        CAPI[Contract.Api<br/>web]
        CGRPC[Contract.Grpc<br/>web]
    end

    subgraph API Gateways
        GY[Gateway.Yarp<br/>web]
        GO[Gateway.Ocelot<br/>web]
    end

    subgraph Tests
        IUT[Identity.UnitTests<br/>xunit]
        IIT[Identity.IntegrationTests<br/>xunit]
        CUT[Contract.UnitTests<br/>xunit]
        CIT[Contract.IntegrationTests<br/>xunit]
    end

    BA --> BC
    IA --> ID
    IA --> BC
    II --> IA
    IAPI --> II
    IAPI --> BA
    IAPI --> CGRPC
    IGRPC --> II
    IGRPC --> BA

    CA --> CD
    CA --> BC
    CI --> CA
    CAPI --> CI
    CAPI --> BA
    CAPI --> IGRPC
    CGRPC --> CI

    IUT --> IA
    IUT --> BA
    IIT --> IAPI
    CUT --> CA
    CUT --> BC
    CIT --> CAPI
```

### Complete .csproj Files for All 18 Projects

---

#### 1. BuildingBlocks.Common

```xml
<!-- src/BuildingBlocks/BuildingBlocks.Common/BuildingBlocks.Common.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <!-- Needs ASP.NET Core types like HttpContext for middleware -->
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
```

**References:** None (leaf dependency)
**Provides:** BaseEntity, AuditableEntity, ApiResponse, PaginatedResult, IRepository, exceptions, middleware

---

#### 2. BuildingBlocks.Authentication

```xml
<!-- src/BuildingBlocks/BuildingBlocks.Authentication/BuildingBlocks.Authentication.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="System.IdentityModel.Tokens.Jwt" Version="7.6.3" />
    <PackageReference Include="Microsoft.IdentityModel.Tokens" Version="7.6.3" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks.Common\BuildingBlocks.Common.csproj" />
  </ItemGroup>
</Project>
```

**References:** BuildingBlocks.Common
**Provides:** JwtTokenHandler, PasswordService, IPasswordService, JwtSettings, TokenResponse, AuthenticationExtensions

---

#### 3. Identity.Domain

```xml
<!-- src/Services/Identity/Identity.Domain/Identity.Domain.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Common\BuildingBlocks.Common.csproj" />
  </ItemGroup>
</Project>
```

**References:** BuildingBlocks.Common (for AuditableEntity base class)
**Provides:** User entity, UserRole enum

---

#### 4. Identity.Application

```xml
<!-- src/Services/Identity/Identity.Application/Identity.Application.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="FluentValidation" Version="11.11.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Identity.Domain\Identity.Domain.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Common\BuildingBlocks.Common.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Authentication\BuildingBlocks.Authentication.csproj" />
  </ItemGroup>
</Project>
```

**References:** Identity.Domain, BuildingBlocks.Common, BuildingBlocks.Authentication
**Provides:** DTOs, IAuthService, AuthService, IUserRepository, validators

---

#### 5. Identity.Infrastructure

```xml
<!-- src/Services/Identity/Identity.Infrastructure/Identity.Infrastructure.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.12" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.12">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Identity.Application\Identity.Application.csproj" />
  </ItemGroup>
</Project>
```

**References:** Identity.Application (gets Domain transitively)
**Provides:** IdentityDbContext, UserRepository

---

#### 6. Identity.Api

```xml
<!-- src/Services/Identity/Identity.Api/Identity.Api.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.12" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.9.0" />
    <PackageReference Include="Grpc.Net.Client" Version="2.67.0" />
    <PackageReference Include="Google.Protobuf" Version="3.29.3" />
    <PackageReference Include="Grpc.Tools" Version="2.67.0">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Identity.Infrastructure\Identity.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Authentication\BuildingBlocks.Authentication.csproj" />
    <!-- Reference Contract.Grpc for gRPC client stubs -->
    <ProjectReference Include="..\..\Contract\Contract.Grpc\Contract.Grpc.csproj" />
  </ItemGroup>
  <ItemGroup>
    <!-- Proto reference for Contract gRPC client -->
    <Protobuf Include="..\..\Contract\Contract.Grpc\Protos\contract.proto" GrpcServices="Client" />
  </ItemGroup>
</Project>
```

**References:** Identity.Infrastructure, BuildingBlocks.Authentication, Contract.Grpc (for gRPC client)
**Provides:** Program.cs entry point, AuthController, REST API endpoints

---

#### 7. Identity.Grpc

```xml
<!-- src/Services/Identity/Identity.Grpc/Identity.Grpc.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <Protobuf Include="Protos\identity.proto" GrpcServices="Server" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="Grpc.AspNetCore" Version="2.67.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Identity.Infrastructure\Identity.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Authentication\BuildingBlocks.Authentication.csproj" />
  </ItemGroup>
</Project>
```

**References:** Identity.Infrastructure, BuildingBlocks.Authentication
**Provides:** gRPC server for IdentityGrpcService, identity.proto definition

---

#### 8. Contract.Domain

```xml
<!-- src/Services/Contract/Contract.Domain/Contract.Domain.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Common\BuildingBlocks.Common.csproj" />
  </ItemGroup>
</Project>
```

**References:** BuildingBlocks.Common (for AuditableEntity base class)
**Provides:** Address entity, Phone entity, AddressType enum, PhoneType enum

---

#### 9. Contract.Application

```xml
<!-- src/Services/Contract/Contract.Application/Contract.Application.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="FluentValidation" Version="11.11.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Contract.Domain\Contract.Domain.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Common\BuildingBlocks.Common.csproj" />
  </ItemGroup>
</Project>
```

**References:** Contract.Domain, BuildingBlocks.Common
**Provides:** DTOs, IAddressService, IPhoneService, AddressService, PhoneService, IAddressRepository, IPhoneRepository, validators

---

#### 10. Contract.Infrastructure

```xml
<!-- src/Services/Contract/Contract.Infrastructure/Contract.Infrastructure.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.12" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.12">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Contract.Application\Contract.Application.csproj" />
  </ItemGroup>
</Project>
```

**References:** Contract.Application (gets Domain transitively)
**Provides:** ContractDbContext, AddressRepository, PhoneRepository

---

#### 11. Contract.Api

```xml
<!-- src/Services/Contract/Contract.Api/Contract.Api.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.12" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.9.0" />
    <PackageReference Include="Grpc.Net.Client" Version="2.67.0" />
    <PackageReference Include="Google.Protobuf" Version="3.29.3" />
    <PackageReference Include="Grpc.Tools" Version="2.67.0">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Contract.Infrastructure\Contract.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\BuildingBlocks.Authentication\BuildingBlocks.Authentication.csproj" />
    <!-- Reference Identity.Grpc for gRPC client stubs -->
    <ProjectReference Include="..\..\Identity\Identity.Grpc\Identity.Grpc.csproj" />
  </ItemGroup>
  <ItemGroup>
    <!-- Proto reference for Identity gRPC client -->
    <Protobuf Include="..\..\Identity\Identity.Grpc\Protos\identity.proto" GrpcServices="Client" />
  </ItemGroup>
</Project>
```

**References:** Contract.Infrastructure, BuildingBlocks.Authentication, Identity.Grpc (for gRPC client)
**Provides:** Program.cs entry point, AddressController, PhoneController, REST API endpoints

---

#### 12. Contract.Grpc

```xml
<!-- src/Services/Contract/Contract.Grpc/Contract.Grpc.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <Protobuf Include="Protos\contract.proto" GrpcServices="Server" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="Grpc.AspNetCore" Version="2.67.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Contract.Infrastructure\Contract.Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

**References:** Contract.Infrastructure
**Provides:** gRPC server for AddressGrpcService/PhoneGrpcService, contract.proto definition

---

#### 13. Gateway.Yarp

```xml
<!-- src/ApiGateways/Gateway.Yarp/Gateway.Yarp.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Yarp.ReverseProxy" Version="2.1.0" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.12" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.9.0" />
  </ItemGroup>
</Project>
```

**References:** None (standalone reverse proxy)
**Provides:** YARP reverse proxy with config-based routing to Identity.Api and Contract.Api

---

#### 14. Gateway.Ocelot

```xml
<!-- src/ApiGateways/Gateway.Ocelot/Gateway.Ocelot.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Ocelot" Version="23.4.3" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="8.0.12" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.9.0" />
  </ItemGroup>
</Project>
```

**References:** None (standalone API gateway)
**Provides:** Ocelot gateway with route configuration to Identity.Api and Contract.Api

---

#### 15. Identity.UnitTests

```xml
<!-- tests/Identity.UnitTests/Identity.UnitTests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
    <PackageReference Include="Moq" Version="4.20.72" />
    <PackageReference Include="FluentAssertions" Version="6.12.2" />
    <PackageReference Include="coverlet.collector" Version="6.0.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Services\Identity\Identity.Application\Identity.Application.csproj" />
    <ProjectReference Include="..\..\src\BuildingBlocks\BuildingBlocks.Authentication\BuildingBlocks.Authentication.csproj" />
  </ItemGroup>
</Project>
```

**References:** Identity.Application, BuildingBlocks.Authentication
**Tests:** AuthService, PasswordHelper, validators

---

#### 16. Identity.IntegrationTests

```xml
<!-- tests/Identity.IntegrationTests/Identity.IntegrationTests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="8.0.12" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="8.0.12" />
    <PackageReference Include="FluentAssertions" Version="6.12.2" />
    <PackageReference Include="coverlet.collector" Version="6.0.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Services\Identity\Identity.Api\Identity.Api.csproj" />
  </ItemGroup>
</Project>
```

**References:** Identity.Api (gets entire chain transitively)
**Tests:** HTTP endpoint integration tests via WebApplicationFactory

---

#### 17. Contract.UnitTests

```xml
<!-- tests/Contract.UnitTests/Contract.UnitTests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
    <PackageReference Include="Moq" Version="4.20.72" />
    <PackageReference Include="FluentAssertions" Version="6.12.2" />
    <PackageReference Include="coverlet.collector" Version="6.0.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Services\Contract\Contract.Application\Contract.Application.csproj" />
    <ProjectReference Include="..\..\src\BuildingBlocks\BuildingBlocks.Common\BuildingBlocks.Common.csproj" />
  </ItemGroup>
</Project>
```

**References:** Contract.Application, BuildingBlocks.Common
**Tests:** AddressService, PhoneService, validators

---

#### 18. Contract.IntegrationTests

```xml
<!-- tests/Contract.IntegrationTests/Contract.IntegrationTests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="8.0.12" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="8.0.12" />
    <PackageReference Include="FluentAssertions" Version="6.12.2" />
    <PackageReference Include="coverlet.collector" Version="6.0.2">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Services\Contract\Contract.Api\Contract.Api.csproj" />
  </ItemGroup>
</Project>
```

**References:** Contract.Api (gets entire chain transitively)
**Tests:** HTTP endpoint integration tests via WebApplicationFactory

---

## Reference Chain Summary Table

| # | Project | Type | References | NuGet Packages |
|---|---------|------|------------|----------------|
| 1 | BuildingBlocks.Common | classlib | — | FrameworkReference: AspNetCore.App |
| 2 | BuildingBlocks.Authentication | classlib | Common | JWT, IdentityModel.Tokens |
| 3 | Identity.Domain | classlib | Common | — |
| 4 | Identity.Application | classlib | Domain, Common, Authentication | FluentValidation |
| 5 | Identity.Infrastructure | classlib | Application | EF Core SqlServer, EF Tools |
| 6 | Identity.Api | web | Infrastructure, Authentication, Contract.Grpc | OpenApi, Swashbuckle, Grpc.Net.Client |
| 7 | Identity.Grpc | web | Infrastructure, Authentication | Grpc.AspNetCore |
| 8 | Contract.Domain | classlib | Common | — |
| 9 | Contract.Application | classlib | Domain, Common | FluentValidation |
| 10 | Contract.Infrastructure | classlib | Application | EF Core SqlServer, EF Tools |
| 11 | Contract.Api | web | Infrastructure, Authentication, Identity.Grpc | OpenApi, Swashbuckle, Grpc.Net.Client |
| 12 | Contract.Grpc | web | Infrastructure | Grpc.AspNetCore |
| 13 | Gateway.Yarp | web | — | Yarp.ReverseProxy, OpenApi, Swashbuckle |
| 14 | Gateway.Ocelot | web | — | Ocelot, OpenApi, Swashbuckle |
| 15 | Identity.UnitTests | test | Application, Authentication | xunit, Moq, FluentAssertions |
| 16 | Identity.IntegrationTests | test | Identity.Api | xunit, Mvc.Testing, EF InMemory |
| 17 | Contract.UnitTests | test | Application, Common | xunit, Moq, FluentAssertions |
| 18 | Contract.IntegrationTests | test | Contract.Api | xunit, Mvc.Testing, EF InMemory |

### Circular Dependency Note

⚠️ **Identity.Api references Contract.Grpc** AND **Contract.Api references Identity.Grpc** — this creates a cross-service dependency at the API layer. This is intentional for gRPC client generation. However, the `.proto` files should be referenced as `GrpcServices="Client"` in the consumer to avoid compiling server stubs.

**Alternative approach** to avoid the cross-reference: Extract proto files into a shared `Protos` library project:

```
src/BuildingBlocks/BuildingBlocks.Protos/
  ├── BuildingBlocks.Protos.csproj
  ├── identity.proto
  └── contract.proto
```

Both API projects would then reference `BuildingBlocks.Protos` instead of cross-referencing each other's Grpc projects. This eliminates the circular dependency concern.

---

_Detail document created on February 26, 2026_
