namespace Platform.Identity.API.Application.Features.UserProfiles.Commands.UpsertCurrentUserProfile;

public sealed class UpsertCurrentUserProfileRequest
{
    public string? DisplayName { get; init; }
    public string? Bio { get; init; }
    public string? Location { get; init; }
    public string? Gender { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string? PhoneNumber { get; init; }
}
