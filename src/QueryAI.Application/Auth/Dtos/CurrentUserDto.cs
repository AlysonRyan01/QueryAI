using QueryAI.Domain.Users.Entities;

namespace QueryAI.Application.Auth.Dtos;

public sealed record CurrentUserDto(Guid Id, string Name, string Email)
{
    public static CurrentUserDto From(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new CurrentUserDto(user.Id, user.Name, user.Email);
    }
}
