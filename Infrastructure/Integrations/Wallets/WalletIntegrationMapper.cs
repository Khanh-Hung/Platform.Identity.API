using Platform.BuildingBlocks.Responses;
using Platform.Wallet.Grpc;

namespace Platform.Identity.API.Infrastructure.Integrations.Wallets;

public static class WalletIntegrationMapper
{
    public static IntegrationResult<bool> ToEnsureWalletResult(this EnsureWalletResponse response)
    {
        if (response.Status is null || !response.Status.IsSuccess)
        {
            return IntegrationResult<bool>.Failure(
                IntegrationErrorType.Unknown,
                response.Status?.Errors.FirstOrDefault() ?? "Wallet integration failed.");
        }

        return IntegrationResult<bool>.Success(true);
    }
}
