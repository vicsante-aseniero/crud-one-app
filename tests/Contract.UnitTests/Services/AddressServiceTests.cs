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
        result.Should().NotBeNull();
        result.Street.Should().Be("123 Main St");
        result.City.Should().Be("Springfield");
        result.Type.Should().Be("Home");
        result.IsPrimary.Should().BeTrue();
        _addressRepoMock.Verify(r => r.AddAsync(It.IsAny<Address>()), Times.Once);
        _addressRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithPrimaryFlag_ClearsExistingPrimary()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new CreateAddressDto(
            userId, "456 Oak Ave", "Chicago", "IL", "60601", "USA", "Work", true);

        // Act
        await _addressService.CreateAsync(request);

        // Assert
        _addressRepoMock.Verify(r => r.ClearPrimaryAsync(userId), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ThrowsNotFoundException()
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
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateAsync_WithExistingId_ReturnsUpdatedDto()
    {
        // Arrange
        var address = new Address
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Street = "Old Street",
            City = "Old City",
            State = "IL",
            ZipCode = "62701",
            Country = "USA",
            Type = AddressType.Home
        };

        _addressRepoMock.Setup(r => r.GetByIdAsync(address.Id))
            .ReturnsAsync(address);

        var updateDto = new UpdateAddressDto("New Street", "New City", null, null, null, null, null);

        // Act
        var result = await _addressService.UpdateAsync(address.Id, updateDto);

        // Assert
        result.Street.Should().Be("New Street");
        result.City.Should().Be("New City");
        _addressRepoMock.Verify(r => r.Update(address), Times.Once);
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
        result.Should().BeTrue();
        _addressRepoMock.Verify(r => r.Remove(address), Times.Once);
        _addressRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}
