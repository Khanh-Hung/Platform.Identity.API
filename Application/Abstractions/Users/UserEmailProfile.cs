namespace Platform.Identity.API.Application.Abstractions.Users;

public sealed class UserEmailProfile
{
    public required Guid Id { get; init; }
    public required Guid IdentityId { get; init; }
    public required string UserName { get; init; }
    public required string Email { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
}
