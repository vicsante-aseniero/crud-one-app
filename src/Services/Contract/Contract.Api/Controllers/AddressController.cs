namespace Contract.Api.Controllers;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AddressController : ControllerBase
{
    private readonly IAddressService _addressService;

    public AddressController(IAddressService addressService)
    {
        _addressService = addressService;
    }

    /// <summary>
    /// Create a new address for a user.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AddressDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateAddressDto request)
    {
        var result = await _addressService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<AddressDto>.Success(result, "Address created successfully."));
    }

    /// <summary>
    /// Get an address by its ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _addressService.GetByIdAsync(id);
        return Ok(ApiResponse<AddressDto>.Success(result));
    }

    /// <summary>
    /// Get all addresses for a specific user.
    /// </summary>
    [HttpGet("user/{userId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<AddressDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByUserId(Guid userId)
    {
        var result = await _addressService.GetByUserIdAsync(userId);
        return Ok(ApiResponse<IEnumerable<AddressDto>>.Success(result));
    }

    /// <summary>
    /// Update an existing address.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAddressDto request)
    {
        var result = await _addressService.UpdateAsync(id, request);
        return Ok(ApiResponse<AddressDto>.Success(result, "Address updated successfully."));
    }

    /// <summary>
    /// Delete an address.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _addressService.DeleteAsync(id);
        return Ok(ApiResponse<bool>.Success(result, "Address deleted successfully."));
    }
}
