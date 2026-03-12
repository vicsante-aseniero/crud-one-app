using Contract.Application.Interfaces;
using Contract.Application.Services;
using Contract.Grpc.Services;
using Contract.Infrastructure.Data;
using Contract.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<ContractDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Application Services
builder.Services.AddScoped<IAddressRepository, AddressRepository>();
builder.Services.AddScoped<IPhoneRepository, PhoneRepository>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IPhoneService, PhoneService>();

// gRPC
builder.Services.AddGrpc();

var app = builder.Build();

// Map gRPC service
app.MapGrpcService<ContractGrpcService>();
app.MapGet("/", () => "Contract gRPC service is running. Use a gRPC client to communicate.");

app.Run();
