using AutoPress.Models.Users;
using AutoPress.Storage.Entities;

namespace AutoPress.Query.Projections;

public static class UserProjections
{
    public static IQueryable<UserDto> ToUserDtos(this IQueryable<UserEntity> query)
        => query.Select(user => new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Type = user.Type,
            CreatedAt = user.CreatedAt,
            IsPasswordPresent = user.Password != null,
            PasswordUpdatedAt = user.PasswordSetAt
        });
}
