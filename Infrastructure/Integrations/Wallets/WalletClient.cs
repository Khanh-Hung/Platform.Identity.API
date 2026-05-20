using Microsoft.Extensions.Options;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Abstractions.Integrations.Wallets;
using Platform.Wallet.Grpc;

namespace Platform.Identity.API.Infrastructure.Integrations.Wallets;

public sealed class WalletClient : IWalletClient
{
    private readonly WalletIntegration.WalletIntegrationClient _client;
    private readonly Configurations.WalletClientOptions _options;

    public WalletClient(WalletIntegration.WalletIntegrationClient client, IOptions<Configurations.WalletClientOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task<IntegrationResult<bool>> EnsureWalletAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Address))
        {
            return IntegrationResult<bool>.Failure(
                IntegrationErrorType.InvalidConfiguration,
                $"{WalletIntegrationDefinition.Name} integration address is not configured.");
        }

        return await Platform.Identity.API.Infrastructure.Integrations.GrpcIntegrationExecutor.ExecuteAsync(
            WalletIntegrationDefinition.Name,
            token => _client.EnsureWalletAsync(
                new EnsureWalletRequest { UserId = userId.ToString() },
                cancellationToken: token).ResponseAsync,
            response => response.ToEnsureWalletResult(),
            cancellationToken);
    }
}
