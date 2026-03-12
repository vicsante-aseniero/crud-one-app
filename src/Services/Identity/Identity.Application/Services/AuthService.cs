namespace Identity.Application.Services;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using BuildingBlocks.Authentication.Handlers;
using BuildingBlocks.Authentication.Services;
using BuildingBlocks.Common.Exceptions;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly JwtTokenHandler _jwtTokenHandler;

    public AuthService(
        IUserRepository userRepository,
        IPasswordService passwordService,
        JwtTokenHandler jwtTokenHandler)
    {
        _userRepository = userRepository;
        _passwordService = passwordService;
        _jwtTokenHandler = jwtTokenHandler;
    }

    public async Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        // Check if user already exists by email
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser is not null)
            throw new BadRequestException("User with this email already exists.");

        // Check if username is taken
        var existingUsername = await _userRepository.GetByUsernameAsync(request.Username);
        if (existingUsername is not null)
            throw new BadRequestException("Username is already taken.");

        // Validate password confirmation
        if (request.Password != request.ConfirmPassword)
            throw new BadRequestException("Passwords do not match.");

        // Create password hash and salt
        _passwordService.CreatePasswordHash(
            request.Password,
            out byte[] passwordHash,
            out byte[] passwordSalt);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            Role = UserRole.User,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        // Generate JWT token
        var token = _jwtTokenHandler.GenerateToken(
            user.Id, user.Email, user.Username, user.Role.ToString());

        return new LoginResponseDto(
            Token: token.Token,
            RefreshToken: token.RefreshToken,
            Expiration: token.Expiration,
            User: MapToDto(user));
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email)
            ?? throw new NotFoundException("User not found.");

        if (!user.IsActive)
            throw new UnauthorizedException("User account is deactivated.");

        // Verify password
        if (!_passwordService.VerifyPasswordHash(
            request.Password, user.PasswordHash, user.PasswordSalt))
            throw new UnauthorizedException("Invalid credentials.");

        // Generate JWT token
        var token = _jwtTokenHandler.GenerateToken(
            user.Id, user.Email, user.Username, user.Role.ToString());

        return new LoginResponseDto(
            Token: token.Token,
            RefreshToken: token.RefreshToken,
            Expiration: token.Expiration,
            User: MapToDto(user));
    }

    public async Task<UserDto> GetUserByIdAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException($"User with ID {userId} not found.");
        return MapToDto(user);
    }

    public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(MapToDto);
    }

    public async Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserDto request)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException($"User with ID {userId} not found.");

        // Check if new username is taken by another user
        if (request.Username is not null)
        {
            var existingUsername = await _userRepository.GetByUsernameAsync(request.Username);
            if (existingUsername is not null && existingUsername.Id != userId)
                throw new BadRequestException("Username is already taken.");
        }

        user.FirstName = request.FirstName ?? user.FirstName;
        user.LastName = request.LastName ?? user.LastName;
        user.Username = request.Username ?? user.Username;
        user.UpdatedAt = DateTime.UtcNow;

        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();

        return MapToDto(user);
    }

    public async Task<bool> DeleteUserAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException($"User with ID {userId} not found.");

        user.IsActive = false; // Soft delete
        user.UpdatedAt = DateTime.UtcNow;
        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();

        return true;
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        return await Task.FromResult(_jwtTokenHandler.ValidateToken(token));
    }

    private static UserDto MapToDto(User user) => new(
        Id: user.Id,
        Username: user.Username,
        Email: user.Email,
        FirstName: user.FirstName,
        LastName: user.LastName,
        Role: user.Role.ToString(),
        IsActive: user.IsActive);
}
