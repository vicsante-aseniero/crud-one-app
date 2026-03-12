namespace Contract.Api.Controllers;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PhoneController : ControllerBase
{
    private readonly IPhoneService _phoneService;

    public PhoneController(IPhoneService phoneService)
    {
        _phoneService = phoneService;
    }

    /// <summary>
    /// Create a new phone number for a user.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<PhoneDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreatePhoneDto request)
    {
        var result = await _phoneService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<PhoneDto>.Success(result, "Phone created successfully."));
    }

    /// <summary>
    /// Get a phone number by its ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PhoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _phoneService.GetByIdAsync(id);
        return Ok(ApiResponse<PhoneDto>.Success(result));
    }

    /// <summary>
    /// Get all phone numbers for a specific user.
    /// </summary>
    [HttpGet("user/{userId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PhoneDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByUserId(Guid userId)
    {
        var result = await _phoneService.GetByUserIdAsync(userId);
        return Ok(ApiResponse<IEnumerable<PhoneDto>>.Success(result));
    }

    /// <summary>
    /// Update an existing phone number.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PhoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePhoneDto request)
    {
        var result = await _phoneService.UpdateAsync(id, request);
        return Ok(ApiResponse<PhoneDto>.Success(result, "Phone updated successfully."));
    }

    /// <summary>
    /// Delete a phone number.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _phoneService.DeleteAsync(id);
        return Ok(ApiResponse<bool>.Success(result, "Phone deleted successfully."));
    }
}
