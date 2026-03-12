namespace Contract.IntegrationTests.Endpoints;

using System.Net;
using System.Net.Http.Json;
using Contract.Application.DTOs;
using FluentAssertions;
using Xunit;

public class AddressEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AddressEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAddresses_WithoutAuth_Returns401Unauthorized()
    {
        // Act
        var response = await _client.GetAsync($"/api/address/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateAddress_WithoutAuth_Returns401Unauthorized()
    {
        // Arrange
        var request = new CreateAddressDto(
            Guid.NewGuid(), "123 Main St", "Springfield",
            "IL", "62701", "USA", "Home", true);

        // Act
        var response = await _client.PostAsJsonAsync("/api/address", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
