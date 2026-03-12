namespace Identity.Application.Interfaces;

using Identity.Application.DTOs;

public interface IAuthService
{
    Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request);
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
    Task<UserDto> GetUserByIdAsync(Guid userId);
    Task<IEnumerable<UserDto>> GetAllUsersAsync();
    Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserDto request);
    Task<bool> DeleteUserAsync(Guid userId);
    Task<bool> ValidateTokenAsync(string token);
}
