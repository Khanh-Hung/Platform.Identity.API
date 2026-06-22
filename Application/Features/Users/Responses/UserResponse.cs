namespace Platform.Identity.API.Application.Features.Users.Responses;

public sealed class UserResponse
{
    public required Guid Id { get; set; }
    public required Guid IdentityId { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public List<string> Roles { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}
