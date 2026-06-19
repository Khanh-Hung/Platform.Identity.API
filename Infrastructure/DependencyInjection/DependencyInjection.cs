using Microsoft.EntityFrameworkCore;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Infrastructure.DependencyInjection;
using Platform.SystemContext.DependencyInjection;
using Platform.BuildingBlocks.DependencyInjection;
using Platform.Infrastructure.Data;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Application.Features.Users.Services;
using Platform.Identity.API.Infrastructure.Keycloak;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Constants;
using Platform.Identity.API.Infrastructure.Outbox;
using Platform.Identity.API.Infrastructure.Persistence.Inbox;
using Platform.Messaging.DependencyInjection;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Consumers;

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
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddScoped<IUserReadService, UserReadService>();
        services.AddOptions<KeycloakUserRegisteredConsumerOptions>()
            .Bind(configuration.GetSection(ConfigurationSections.KeycloakUserRegisteredMessaging))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Topic), ConfigurationValidationMessages.KeycloakUserRegisteredTopicRequired)
            .Validate(options => !string.IsNullOrWhiteSpace(options.DeadLetterTopic), ConfigurationValidationMessages.KeycloakUserRegisteredDeadLetterTopicRequired)
            .Validate(options => !string.IsNullOrWhiteSpace(options.GroupId), ConfigurationValidationMessages.KeycloakUserRegisteredGroupIdRequired)
            .Validate(options => options.MaxRetryCount is > 0, ConfigurationValidationMessages.KeycloakUserRegisteredMaxRetryCountInvalid)
            .Validate(options => options.BaseRetryDelaySeconds is > 0, ConfigurationValidationMessages.KeycloakUserRegisteredBaseRetryDelayInvalid)
            .Validate(options => options.MaxRetryDelaySeconds is > 0, ConfigurationValidationMessages.KeycloakUserRegisteredMaxRetryDelayInvalid)
            .Validate(
                options => options.MaxRetryDelaySeconds >= options.BaseRetryDelaySeconds,
                ConfigurationValidationMessages.KeycloakUserRegisteredRetryDelayRangeInvalid)
            .ValidateOnStart();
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
        services.AddOptions<StoreCreatedConsumerOptions>()
            .Bind(configuration.GetSection(ConfigurationSections.StoreCreatedMessaging))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Topic), ConfigurationValidationMessages.StoreCreatedTopicRequired)
            .Validate(options => !string.IsNullOrWhiteSpace(options.DeadLetterTopic), ConfigurationValidationMessages.StoreCreatedDeadLetterTopicRequired)
            .Validate(options => !string.IsNullOrWhiteSpace(options.GroupId), ConfigurationValidationMessages.StoreCreatedGroupIdRequired)
            .Validate(options => options.MaxRetryCount is > 0, ConfigurationValidationMessages.StoreCreatedMaxRetryCountInvalid)
            .Validate(options => options.BaseRetryDelaySeconds is > 0, ConfigurationValidationMessages.StoreCreatedBaseRetryDelayInvalid)
            .Validate(options => options.MaxRetryDelaySeconds is > 0, ConfigurationValidationMessages.StoreCreatedMaxRetryDelayInvalid)
            .Validate(
                options => options.MaxRetryDelaySeconds >= options.BaseRetryDelaySeconds,
                ConfigurationValidationMessages.StoreCreatedRetryDelayRangeInvalid)
            .ValidateOnStart();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddHostedService<KeycloakUserRegisteredConsumerService>();
        services.AddHostedService<StoreCreatedConsumerService>();
        services.AddHostedService<OutboxDispatcher>();
        services.AddHostedService<OutboxCleanupService>();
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
