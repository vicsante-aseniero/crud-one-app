namespace Contract.IntegrationTests.Endpoints;

using System.Net;
using System.Net.Http.Json;
using Contract.Application.DTOs;
using FluentAssertions;
using Xunit;

public class PhoneEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public PhoneEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetPhones_WithoutAuth_Returns401Unauthorized()
    {
        // Act
        var response = await _client.GetAsync($"/api/phone/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreatePhone_WithoutAuth_Returns401Unauthorized()
    {
        // Arrange
        var request = new CreatePhoneDto(
            Guid.NewGuid(), "555-1234", "+1", "Mobile", true);

        // Act
        var response = await _client.PostAsJsonAsync("/api/phone", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
