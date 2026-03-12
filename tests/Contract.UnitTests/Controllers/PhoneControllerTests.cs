namespace Contract.UnitTests.Controllers;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using Contract.Api.Controllers;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FluentAssertions;
using Xunit;

public class PhoneControllerTests
{
    private readonly Mock<IPhoneService> _phoneServiceMock;
    private readonly PhoneController _controller;

    public PhoneControllerTests()
    {
        _phoneServiceMock = new Mock<IPhoneService>();
        _controller = new PhoneController(_phoneServiceMock.Object);
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreatedResult()
    {
        // Arrange
        var request = new CreatePhoneDto(
            Guid.NewGuid(), "555-1234", "+1", "Mobile", true);

        var phoneDto = new PhoneDto(
            Guid.NewGuid(), request.UserId, "555-1234", "+1", "Mobile", true);

        _phoneServiceMock.Setup(s => s.CreateAsync(request))
            .ReturnsAsync(phoneDto);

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
        var phoneDto = new PhoneDto(
            id, Guid.NewGuid(), "555-1234", "+1", "Mobile", true);

        _phoneServiceMock.Setup(s => s.GetByIdAsync(id))
            .ReturnsAsync(phoneDto);

        // Act
        var result = await _controller.GetById(id);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }
}
