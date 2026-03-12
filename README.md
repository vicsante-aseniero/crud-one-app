# CRUD Blog App

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Angular](https://img.shields.io/badge/Angular-20.1-DD0031?logo=angular)](https://angular.dev/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.8-3178C6?logo=typescript)](https://www.typescriptlang.org/)
[![Docker](https://img.shields.io/badge/DevContainer-Enabled-2496ED?logo=docker)](https://containers.dev/)
[![gRPC](https://img.shields.io/badge/gRPC-2.67-244C5A?logo=grpc)](https://grpc.io/)

A full-stack CRUD application built with **Angular 20.1** and **.NET 8.0 Microservices**, featuring Clean Architecture, gRPC inter-service communication, dual API Gateways (YARP & Ocelot), and JWT authentication. Designed for development in VS Code DevContainers.

## 🏗️ Architecture

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────────────────────┐
│   Angular UI    │────▶│  API Gateway    │────▶│        Microservices            │
│   Port: 4200    │     │  YARP / Ocelot  │     │                                 │
└─────────────────┘     │  Port: 5200     │     │  ┌──────────┐ ┌──────────────┐  │
                        └─────────────────┘     │  │ Identity │ │  Contract    │  │
                                                │  │ API:5010 │ │  API:5020    │  │
                                                │  │ gRPC     │ │  gRPC       │  │
                                                │  └──────────┘ └──────────────┘  │
                                                └─────────────────────────────────┘
                                                          │           │
                                                ┌─────────────────────────────────┐
                                                │       MS SQL Server 2022        │
                                                │          Port: 1433             │
                                                └─────────────────────────────────┘
```

## 📋 Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Docker Engine + Docker Compose)
- [Visual Studio Code](https://code.visualstudio.com/)
- [Dev Containers extension](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers)

## 🚀 Quick Start

### Using DevContainer (Recommended)

1. **Clone the repository**

   ```bash
   git clone <repository-url>
   cd crud-blog-app
   ```

2. **Open in VS Code**

   ```bash
   code .
   ```

3. **Reopen in Container**
   - Press `F1` and select **Dev Containers: Reopen in Container**
   - Wait for the container to build (first time takes ~5 minutes)

4. **Start Development**

   ```bash
   # Terminal 1: Start Identity API
   dotnet run --project src/Services/Identity/Identity.Api

   # Terminal 2: Start Contract API
   dotnet run --project src/Services/Contract/Contract.Api

   # Terminal 3: Start API Gateway (YARP or Ocelot)
   dotnet run --project src/ApiGateways/Gateway.Yarp

   # Terminal 4: Start Angular UI
   cd ui && npm start
   ```

5. **Access Applications**
   | Service | URL |
   |---------|-----|
   | Angular UI | http://localhost:4200 |
   | API Gateway (YARP) | http://localhost:5200 |
   | Identity API | http://localhost:5010/swagger |
   | Contract API | http://localhost:5020/swagger |
   | MS SQL Server | localhost:1433 |

## 📁 Project Structure

```
crud-blog-app/
├── src/
│   ├── ApiGateways/                      # API Gateway Layer
│   │   ├── Gateway.Yarp/                 # YARP reverse proxy
│   │   └── Gateway.Ocelot/              # Ocelot API gateway
│   │
│   ├── BuildingBlocks/                   # Shared Libraries
│   │   ├── BuildingBlocks.Common/        # Base entities, exceptions, middleware
│   │   ├── BuildingBlocks.Authentication/# JWT auth, password hashing
│   │   └── BuildingBlocks.Protos/        # gRPC proto definitions
│   │
│   └── Services/                         # Microservices
│       ├── Identity/                     # Identity Bounded Context
│       │   ├── Identity.Domain/          # Entities, enums
│       │   ├── Identity.Application/     # Services, DTOs, validators
│       │   ├── Identity.Infrastructure/  # EF Core, repositories
│       │   ├── Identity.Api/             # REST controllers
│       │   └── Identity.Grpc/            # gRPC service host
│       └── Contract/                     # Contract Bounded Context
│           ├── Contract.Domain/          # Entities, enums
│           ├── Contract.Application/     # Services, DTOs, validators
│           ├── Contract.Infrastructure/  # EF Core, repositories
│           ├── Contract.Api/             # REST controllers
│           └── Contract.Grpc/            # gRPC service host
│
├── tests/                                # Test Projects
│   ├── Identity.UnitTests/
│   ├── Identity.IntegrationTests/
│   ├── Contract.UnitTests/
│   └── Contract.IntegrationTests/
│
├── ui/                                   # Angular 20.1 Frontend
│
├── .devcontainer/                        # DevContainer configuration
├── .github/                              # GitHub Actions workflows
├── .vscode/                              # VS Code settings
├── plans/                                # Architecture planning docs
│
├── Directory.Build.props                 # Shared build properties
├── Directory.Packages.props              # Central NuGet package management
├── crud-app.sln                          # Solution file (15 projects)
├── ANALYZED.md                           # Technical analysis
└── README.md                             # This file
```

## 🛠️ Development Commands

### .NET Services

```bash
# Build all projects
dotnet build

# Run all tests
dotnet test

# Run specific service with hot reload
dotnet watch run --project src/Services/Identity/Identity.Api
dotnet watch run --project src/Services/Contract/Contract.Api

# Run API Gateway
dotnet watch run --project src/ApiGateways/Gateway.Yarp
```

### Angular UI

```bash
cd ui

# Development server
npm start

# Build production
npm run build

# Run tests
npm test
```

### VS Code Tasks

Use `Ctrl+Shift+P` → **Tasks: Run Task** to access:

- `build api` / `build grpc` - Compile projects
- `watch api` / `watch grpc` - Hot reload development
- `Start Server with Host` - Angular dev server

### Debug Configurations

Use `F5` with these launch configurations:

- `.NET Core Launch (coreclr) - API` - Debug REST API
- `.NET Core Launch (coreclr) - GRPC` - Debug gRPC service
- `ng serve` - Debug Angular in Chrome
- `ng test` - Debug Angular tests

## 🔧 Technology Stack

| Layer | Technology | Features |
|-------|-----------|----------|
| **Frontend** | Angular 20.1 | Zoneless change detection, Signals, Standalone components |
| **API Gateway** | YARP / Ocelot | Reverse proxy, route configuration, health checks |
| **REST API** | ASP.NET Core 8.0 | Controllers, Swagger/OpenAPI, JWT auth |
| **RPC** | gRPC with Protobuf | HTTP/2, inter-service communication |
| **Business Logic** | Clean Architecture | Domain, Application, Infrastructure layers |
| **Data Access** | Entity Framework Core 8.0 | SQL Server, Fluent API configuration |
| **Validation** | FluentValidation 11 | Request DTO validation rules |
| **Database** | MS SQL Server 2022 | Relational persistence |
| **Testing** | xUnit, Moq, FluentAssertions | Unit & integration testing |

## 📖 Documentation

For detailed technical analysis, see **[ANALYZED.md](ANALYZED.md)** which covers:

- Complete microservices architecture overview
- Clean Architecture and design pattern analysis
- SOLID, DRY, and other design principles evaluation
- Coding practices review
- Inter-service communication via gRPC
- Security analysis
- Dapr and other improvement recommendations

## 🔐 Database Connection

Default SQL Server credentials (DevContainer):

```
Server: localhost,1433
Database: CrudBlogDb
User: sa
Password: jajnav5@
```

## 📄 License

This project is licensed under the GPL License - see the [LICENSE](LICENSE) file for details.

---

_Built with ❤️ using Angular, .NET 8.0 Microservices, gRPC, and DevContainers_
