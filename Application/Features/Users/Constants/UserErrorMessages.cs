namespace Platform.Identity.API.Application.Features.Users.Constants;

public static class UserErrorMessages
{
    public const string CurrentUserInvalid = "Current user is invalid.";
    public const string CurrentUserTokenDataInvalid = "Current user token data is invalid.";
    public const string UserProfileNotFound = "User profile not found. Please sync the session first.";
    public const string WalletIntegrationNotConfigured = "Wallet integration is not configured.";
    public const string WalletServiceUnavailable = "Wallet service is unavailable.";
    public const string WalletServiceRejectedRequest = "Wallet service rejected the request.";
    public const string WalletIntegrationFailed = "Wallet integration failed.";
}
