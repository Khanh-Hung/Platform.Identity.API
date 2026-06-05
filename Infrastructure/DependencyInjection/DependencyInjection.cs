using Microsoft.EntityFrameworkCore;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Infrastructure.DependencyInjection;
using Platform.SystemContext.DependencyInjection;
using Platform.BuildingBlocks.DependencyInjection;
using Platform.Infrastructure.Data;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Application.Abstractions.Integrations.Wallets;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Application.Features.Users.Services;
using Platform.Identity.API.Infrastructure.Keycloak;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Constants;
using Platform.Identity.API.Infrastructure.Integrations.Wallets;
using Platform.Identity.API.Infrastructure.Outbox;
using Platform.Messaging.DependencyInjection;
using Platform.Wallet.Grpc;

namespace Platform.Identity.API.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<BaseDbContext>(sp => sp.GetRequiredService<IdentityDbContext>());

        services.AddBuildingBlocks();
        services.AddSystemContext();
        services.AddKafkaMessaging(configuration);
        services.AddScoped<IUserReadService, UserReadService>();
        services.AddOptions<IdentityUserSyncedOptions>()
            .Bind(configuration.GetSection(ConfigurationSections.IdentityUserSyncedMessaging))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Topic), ConfigurationValidationMessages.IdentityUserSyncedTopicRequired)
            .Validate(options => !string.IsNullOrWhiteSpace(options.DeadLetterTopic), ConfigurationValidationMessages.IdentityUserSyncedDeadLetterTopicRequired)
            .Validate(options => options.MaxRetryCount is > 0, ConfigurationValidationMessages.IdentityUserSyncedMaxRetryCountInvalid)
            .ValidateOnStart();
        services.AddOptions<OutboxProcessingOptions>()
            .Bind(configuration.GetSection(ConfigurationSections.OutboxProcessing))
            .Validate(options => options.DispatchIntervalSeconds is > 0, ConfigurationValidationMessages.OutboxDispatchIntervalInvalid)
            .Validate(options => options.BaseRetryDelaySeconds is > 0, ConfigurationValidationMessages.OutboxBaseRetryDelayInvalid)
            .Validate(options => options.MaxRetryDelaySeconds is > 0, ConfigurationValidationMessages.OutboxMaxRetryDelayInvalid)
            .Validate(options => options.CleanupIntervalMinutes is > 0, ConfigurationValidationMessages.OutboxCleanupIntervalInvalid)
            .Validate(options => options.ProcessedRetentionDays is > 0, ConfigurationValidationMessages.OutboxProcessedRetentionInvalid)
            .Validate(options => options.CleanupBatchSize is > 0, ConfigurationValidationMessages.OutboxCleanupBatchSizeInvalid)
            .Validate(options => options.MaxRetryDelaySeconds >= options.BaseRetryDelaySeconds, "Messaging:Outbox:MaxRetryDelaySeconds must be greater than or equal to BaseRetryDelaySeconds.")
            .ValidateOnStart();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddHostedService<OutboxDispatcher>();
        services.AddHostedService<OutboxCleanupService>();
        services.AddOptions<WalletClientOptions>()
            .Bind(configuration.GetSection(ConfigurationSections.WalletIntegration))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Address), ConfigurationValidationMessages.WalletIntegrationAddressRequired)
            .ValidateOnStart();
        services.AddGrpcClient<WalletIntegration.WalletIntegrationClient>((sp, options) =>
        {
            var walletOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<WalletClientOptions>>().Value;
            options.Address = new Uri(walletOptions.Address);
        });
        services.AddScoped<IWalletClient, WalletClient>();
        services.Configure<KeycloakAdminOptions>(configuration.GetSection(KeycloakAdminOptions.SectionName));
        services.AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<KeycloakAdminOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/'));
        });

        services.AddInfrastructure(configuration);
        return services;
    }
}
