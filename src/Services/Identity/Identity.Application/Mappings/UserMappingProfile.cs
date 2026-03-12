namespace Identity.Application.Mappings;

using Identity.Application.DTOs;
using Identity.Domain.Entities;

/// <summary>
/// Manual mapping utilities for User entity.
/// Using static methods instead of AutoMapper for simplicity and performance.
/// </summary>
public static class UserMappingProfile
{
    public static UserDto ToDto(User user) => new(
        Id: user.Id,
        Username: user.Username,
        Email: user.Email,
        FirstName: user.FirstName,
        LastName: user.LastName,
        Role: user.Role.ToString(),
        IsActive: user.IsActive);

    public static IEnumerable<UserDto> ToDtoList(IEnumerable<User> users)
        => users.Select(ToDto);
}
