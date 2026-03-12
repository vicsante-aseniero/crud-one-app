namespace Contract.UnitTests.Controllers;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using Contract.Api.Controllers;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FluentAssertions;
using Xunit;

public class AddressControllerTests
{
    private readonly Mock<IAddressService> _addressServiceMock;
    private readonly AddressController _controller;

    public AddressControllerTests()
    {
        _addressServiceMock = new Mock<IAddressService>();
        _controller = new AddressController(_addressServiceMock.Object);
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreatedResult()
    {
        // Arrange
        var request = new CreateAddressDto(
            Guid.NewGuid(), "123 Main St", "Springfield",
            "IL", "62701", "USA", "Home", true);

        var addressDto = new AddressDto(
            Guid.NewGuid(), request.UserId, "123 Main St", "Springfield",
            "IL", "62701", "USA", "Home", true);

        _addressServiceMock.Setup(s => s.CreateAsync(request))
            .ReturnsAsync(addressDto);

        // Act
        var result = await _controller.Create(request);

        // Assert
        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
    }

    [Fact]
    public async Task GetById_WithExistingId_ReturnsOkResult()
    {
        // Arrange
        var id = Guid.NewGuid();
        var addressDto = new AddressDto(
            id, Guid.NewGuid(), "123 Main St", "Springfield",
            "IL", "62701", "USA", "Home", true);

        _addressServiceMock.Setup(s => s.GetByIdAsync(id))
            .ReturnsAsync(addressDto);

        // Act
        var result = await _controller.GetById(id);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }
}
