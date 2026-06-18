namespace Platform.Identity.API.Application.Features.UserProfiles.Responses;

public sealed class UserProfileResponse
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public string? DisplayName { get; init; }
    public string? Bio { get; init; }
    public string? Location { get; init; }
    public string? Gender { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string? PhoneNumber { get; init; }
}
