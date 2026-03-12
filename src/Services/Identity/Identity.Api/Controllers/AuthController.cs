namespace Identity.Api.Controllers;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Register a new user account.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        var result = await _authService.RegisterAsync(request);
        return CreatedAtAction(
            nameof(GetUser),
            new { id = result.User.Id },
            ApiResponse<LoginResponseDto>.Success(result, "User registered successfully."));
    }

    /// <summary>
    /// Authenticate user and receive JWT token.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(ApiResponse<LoginResponseDto>.Success(result, "Login successful."));
    }

    /// <summary>
    /// Get a specific user by ID. Requires authentication.
    /// </summary>
    [Authorize]
    [HttpGet("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(Guid id)
    {
        var result = await _authService.GetUserByIdAsync(id);
        return Ok(ApiResponse<UserDto>.Success(result));
    }

    /// <summary>
    /// Get all active users. Requires Admin role.
    /// </summary>
    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllUsers()
    {
        var result = await _authService.GetAllUsersAsync();
        return Ok(ApiResponse<IEnumerable<UserDto>>.Success(result));
    }

    /// <summary>
    /// Update user details. Requires authentication.
    /// </summary>
    [Authorize]
    [HttpPut("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto request)
    {
        var result = await _authService.UpdateUserAsync(id, request);
        return Ok(ApiResponse<UserDto>.Success(result, "User updated successfully."));
    }

    /// <summary>
    /// Soft-delete (deactivate) a user. Requires authentication.
    /// </summary>
    [Authorize]
    [HttpDelete("users/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var result = await _authService.DeleteUserAsync(id);
        return Ok(ApiResponse<bool>.Success(result, "User deactivated successfully."));
    }
}
