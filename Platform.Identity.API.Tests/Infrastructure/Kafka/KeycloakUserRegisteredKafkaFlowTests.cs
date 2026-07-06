using System.Reflection;
using Confluent.Kafka;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Platform.Application.Abstractions.Caching;
using Platform.Application.Abstractions.Data;
using Platform.BuildingBlocks.Responses;
using Platform.Contracts.Messages.Identity;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;
using Platform.Identity.API.Application.Features.Users.Notifications;
using Platform.Identity.API.Consumers;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.Outbox;
using Platform.Identity.API.Infrastructure.Persistence.Inbox;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Infrastructure.Caching;
using Platform.Infrastructure.Data;
using Platform.Messaging.Abstractions;
using Platform.Messaging.Models;
using Xunit;

namespace Platform.Identity.API.Tests.Infrastructure.Kafka;

public sealed class KeycloakUserRegisteredKafkaFlowTests
{
    [Fact]
    public async Task ProcessMessageAsync_WhenRegistrationArrives_CreatesUserInboxAndDownstreamOutboxEvent()
    {
        var publisher = new StubKafkaMessagePublisher();
        var provider = CreateServiceProvider(publisher);
        var consumer = CreateConsumer(provider, publisher);
        var identityId = Guid.CreateVersion7();
        var message = new IdentityUserRegistered
        {
            MessageId = Guid.CreateVersion7(),
            UserId = identityId,
            UserName = "hung",
            Email = "hung@example.com",
            FirstName = "Khanh",
            LastName = "Hung",
            OccurredAt = DateTime.UtcNow
        };

        var result = await InvokePrivateTaskWithResult<KafkaMessageProcessResult>(
            consumer,
            "ProcessMessageAsync",
            message,
            CancellationToken.None);

        Assert.True(result.IsSuccess);

        await using (var scope = provider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var user = await dbContext.Users.SingleAsync();
            Assert.Equal(identityId, user.IdentityId);
            Assert.Equal("Khanh", user.FirstName);
            Assert.Equal("Hung", user.LastName);

            var inbox = await dbContext.InboxMessages.SingleAsync();
            Assert.Equal(message.MessageId, inbox.MessageId);
            Assert.Equal("identity-api-keycloak-user-registered", inbox.ConsumerGroup);

            var outbox = await dbContext.OutboxMessages.SingleAsync();
            Assert.Equal(IdentityMessageTypes.IdentityUserSynced, outbox.MessageType);
            Assert.Null(outbox.ProcessedAt);
        }

        await DispatchOnceAsync(provider);

        var published = Assert.Single(publisher.PublishedMessages);
        Assert.Equal("identity.user-provisioned", published.Topic);
        var payload = Assert.IsType<IdentityUserSynced>(published.Message);
        Assert.Equal(identityId, payload.UserId);
        Assert.Equal("hung@example.com", payload.Email);
        Assert.Equal("Khanh", payload.FirstName);
        Assert.Equal("Hung", payload.LastName);
    }

    [Fact]
    public async Task ProcessMessageAsync_WhenSameRegistrationIsReplayed_RemainsIdempotent()
    {
        var provider = CreateServiceProvider();
        var consumer = CreateConsumer(provider);
        var identityId = Guid.CreateVersion7();
        var message = new IdentityUserRegistered
        {
            MessageId = Guid.CreateVersion7(),
            UserId = identityId,
            UserName = "hung",
            Email = "hung@example.com",
            OccurredAt = DateTime.UtcNow
        };

        var first = await InvokePrivateTaskWithResult<KafkaMessageProcessResult>(
            consumer,
            "ProcessMessageAsync",
            message,
            CancellationToken.None);
        var second = await InvokePrivateTaskWithResult<KafkaMessageProcessResult>(
            consumer,
            "ProcessMessageAsync",
            message,
            CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);

        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        Assert.Equal(1, await dbContext.Users.CountAsync());
        Assert.Equal(1, await dbContext.InboxMessages.CountAsync());
        Assert.Equal(1, await dbContext.OutboxMessages.CountAsync());
    }

    private static ServiceProvider CreateServiceProvider(StubKafkaMessagePublisher? publisher = null)
    {
        publisher ??= new StubKafkaMessagePublisher();

        var services = new ServiceCollection();
        var databaseName = Guid.CreateVersion7().ToString("N");
        services.AddLogging();
        services.AddDbContext<IdentityDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped<BaseDbContext>(sp => sp.GetRequiredService<IdentityDbContext>());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddSingleton<IRedisService, NullRedisService>();
        services.AddSingleton<IKafkaMessagePublisher>(publisher);
        services.AddSingleton(publisher);
        services.AddSingleton<ISender, HandlerBackedSender>();
        services.AddSingleton(Options.Create(new IdentityUserSyncedOptions
        {
            Topic = "identity.user-provisioned",
            DeadLetterTopic = "identity.user-provisioned.dlt",
            MaxRetryCount = 3
        }));
        services.AddSingleton(Options.Create(new KeycloakUserRegisteredConsumerOptions
        {
            Topic = "identity.user-registered",
            DeadLetterTopic = "identity.user-registered.dlt",
            GroupId = "identity-api-keycloak-user-registered",
            MaxRetryCount = 3,
            BaseRetryDelaySeconds = 5,
            MaxRetryDelaySeconds = 60
        }));
        services.AddSingleton(Options.Create(new OutboxProcessingOptions
        {
            DispatchIntervalSeconds = 5,
            BaseRetryDelaySeconds = 5,
            MaxRetryDelaySeconds = 60,
            CleanupIntervalMinutes = 30,
            ProcessedRetentionDays = 7,
            CleanupBatchSize = 100
        }));

        return services.BuildServiceProvider();
    }

    private static KeycloakUserRegisteredConsumerService CreateConsumer(
        ServiceProvider provider,
        StubKafkaMessagePublisher? publisher = null)
    {
        publisher ??= provider.GetRequiredService<StubKafkaMessagePublisher>();
        return new KeycloakUserRegisteredConsumerService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<IOptions<KeycloakUserRegisteredConsumerOptions>>(),
            new StubKafkaConsumerFactory(),
            publisher,
            NullLogger<KeycloakUserRegisteredConsumerService>.Instance);
    }

    private static async Task DispatchOnceAsync(ServiceProvider provider)
    {
        var dispatcher = new OutboxDispatcher(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<IOptions<IdentityUserSyncedOptions>>(),
            provider.GetRequiredService<IOptions<OutboxProcessingOptions>>(),
            NullLogger<OutboxDispatcher>.Instance);

        var method = typeof(OutboxDispatcher)
            .GetMethod("DispatchBatchAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

        await (Task)method.Invoke(dispatcher, [CancellationToken.None])!;
    }

    private static async Task<T> InvokePrivateTaskWithResult<T>(object instance, string methodName, params object?[] args)
    {
        var method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        return await (Task<T>)method.Invoke(instance, args)!;
    }

    private sealed class StubKafkaConsumerFactory : IKafkaConsumerFactory
    {
        public IConsumer<string, string> Create(string groupId, params string[] topics)
            => throw new NotSupportedException();
    }

    private sealed class StubKafkaMessagePublisher : IKafkaMessagePublisher
    {
        public List<(string Topic, string Key, object Message)> PublishedMessages { get; } = [];

        public Task PublishAsync<TMessage>(string topic, string key, TMessage message, CancellationToken cancellationToken = default)
        {
            PublishedMessages.Add((topic, key, message!));
            return Task.CompletedTask;
        }
    }

    private sealed class HandlerBackedSender : ISender
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public HandlerBackedSender(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest
            => throw new NotSupportedException();

        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is not ProcessKeycloakUserRegisteredMessageCommand command)
                throw new NotSupportedException();

            await using var scope = _scopeFactory.CreateAsyncScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var inboxStore = scope.ServiceProvider.GetRequiredService<IInboxStore>();
            var handler = new ProcessKeycloakUserRegisteredMessageHandler(unitOfWork, inboxStore);
            var result = await handler.Handle(command, cancellationToken);

            if (result.IsSuccess)
            {
                var outboxWriter = scope.ServiceProvider.GetRequiredService<IOutboxWriter>();
                foreach (var notification in command.PreCommitEvents.OfType<IdentityUserSyncedOutboxNotification>())
                {
                    var notificationHandler = new IdentityUserSyncedOutboxNotificationHandler(outboxWriter);
                    await notificationHandler.Handle(notification, cancellationToken);
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return (TResponse)(object)result;
        }

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
