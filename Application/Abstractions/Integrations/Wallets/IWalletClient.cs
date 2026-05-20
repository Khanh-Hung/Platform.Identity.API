using Platform.BuildingBlocks.Responses;

namespace Platform.Identity.API.Application.Abstractions.Integrations.Wallets;

public interface IWalletClient
{
    Task<IntegrationResult<bool>> EnsureWalletAsync(Guid userId, CancellationToken cancellationToken = default);
}
