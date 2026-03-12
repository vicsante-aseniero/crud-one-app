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

// Database
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Authentication services (for AuthService dependency)
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));
builder.Services.AddSingleton<JwtTokenHandler>();
builder.Services.AddSingleton<IPasswordService, PasswordService>();

// Application Services
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

// gRPC
builder.Services.AddGrpc();

var app = builder.Build();

// Map gRPC service
app.MapGrpcService<IdentityGrpcService>();
app.MapGet("/", () => "Identity gRPC service is running. Use a gRPC client to communicate.");

app.Run();
