namespace Contract.UnitTests.Services;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using Contract.Application.Services;
using Contract.Domain.Entities;
using Contract.Domain.Enums;
using BuildingBlocks.Common.Exceptions;
using Moq;
using FluentAssertions;
using Xunit;

public class PhoneServiceTests
{
    private readonly Mock<IPhoneRepository> _phoneRepoMock;
    private readonly PhoneService _phoneService;

    public PhoneServiceTests()
    {
        _phoneRepoMock = new Mock<IPhoneRepository>();
        _phoneService = new PhoneService(_phoneRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidData_ReturnsPhoneDto()
    {
        // Arrange
        var request = new CreatePhoneDto(
            Guid.NewGuid(), "555-1234", "+1", "Mobile", true);

        _phoneRepoMock.Setup(r => r.ClearPrimaryAsync(request.UserId))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _phoneService.CreateAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Number.Should().Be("555-1234");
        result.CountryCode.Should().Be("+1");
        result.Type.Should().Be("Mobile");
        _phoneRepoMock.Verify(r => r.AddAsync(It.IsAny<Phone>()), Times.Once);
        _phoneRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsNotFoundException()
    {
        // Arrange
        var id = Guid.NewGuid();
        _phoneRepoMock.Setup(r => r.GetByIdAsync(id))
            .ReturnsAsync((Phone?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _phoneService.GetByIdAsync(id));
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsPhones()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var phones = new List<Phone>
        {
            new() { Id = Guid.NewGuid(), UserId = userId, Number = "555-1234",
                     CountryCode = "+1", Type = PhoneType.Mobile },
            new() { Id = Guid.NewGuid(), UserId = userId, Number = "555-5678",
                     CountryCode = "+1", Type = PhoneType.Home }
        };

        _phoneRepoMock.Setup(r => r.GetByUserIdAsync(userId))
            .ReturnsAsync(phones);

        // Act
        var result = await _phoneService.GetByUserIdAsync(userId);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task DeleteAsync_WithExistingId_ReturnsTrue()
    {
        // Arrange
        var phone = new Phone
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Number = "555-1234"
        };

        _phoneRepoMock.Setup(r => r.GetByIdAsync(phone.Id))
            .ReturnsAsync(phone);

        // Act
        var result = await _phoneService.DeleteAsync(phone.Id);

        // Assert
        result.Should().BeTrue();
        _phoneRepoMock.Verify(r => r.Remove(phone), Times.Once);
    }
}
