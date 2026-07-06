using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Platform.Application.Abstractions.Data;
using Platform.Contracts.Messages.Identity;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Application.Features.Users.Notifications;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.Messaging;
using Platform.Identity.API.Infrastructure.Outbox;
using Platform.Infrastructure.Data;
using Platform.Messaging.Abstractions;
using Xunit;

namespace Platform.Identity.API.Tests.Infrastructure.Outbox;

public sealed class OutboxFlowTests
{
    [Fact]
    public async Task IdentityUserSyncedNotification_WritesOutbox_AndDispatcherPublishesAndMarksProcessed()
    {
        var services = CreateServices();
        using var provider = services.BuildServiceProvider();

        await EnqueueNotificationAsync(provider, Guid.CreateVersion7(), "hung", "hung@example.com");

        using (var scope = provider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var outboxMessage = await dbContext.OutboxMessages.SingleAsync();
            Assert.Equal(IdentityMessageTypes.IdentityUserSynced, outboxMessage.MessageType);
            Assert.Null(outboxMessage.ProcessedAt);
        }

        await DispatchOnceAsync(provider);

        var publisher = provider.GetRequiredService<FakeKafkaMessagePublisher>();
        var published = Assert.Single(publisher.PublishedMessages);
        Assert.Equal("identity.user-provisioned", published.Topic);
        var payload = Assert.IsType<IdentityUserSynced>(published.Message);
        Assert.Equal("hung", payload.UserName);

        using (var scope = provider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var outboxMessage = await dbContext.OutboxMessages.SingleAsync();
            Assert.NotNull(outboxMessage.ProcessedAt);
            Assert.Null(outboxMessage.NextRetryAt);
            Assert.Null(outboxMessage.Error);
        }
    }

    [Fact]
    public async Task OutboxDispatcher_WhenMaxRetryReached_PublishesDeadLetterEnvelope()
    {
        var publisher = new FakeKafkaMessagePublisher
        {
            FailingTopics = ["identity.user-provisioned"]
        };
        var services = CreateServices(publisher, maxRetryCount: 1);
        using var provider = services.BuildServiceProvider();

        await EnqueueNotificationAsync(provider, Guid.CreateVersion7(), "hung", "hung@example.com");
        await DispatchOnceAsync(provider);

        var deadLetter = Assert.Single(
            publisher.PublishedMessages,
            x => x.Topic == "identity.user-provisioned.dlt");
        var envelope = Assert.IsType<IdentityUserSyncedDeadLetterEnvelope>(deadLetter.Message);
        Assert.Equal(IdentityMessageTypes.IdentityUserSynced, envelope.MessageType);
        Assert.Equal("hung@example.com", envelope.Payload.Email);

        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var outboxMessage = await dbContext.OutboxMessages.SingleAsync();
        Assert.NotNull(outboxMessage.ProcessedAt);
        Assert.Null(outboxMessage.NextRetryAt);
    }

    [Fact]
    public async Task OutboxDispatcher_WhenPublishFailsBeforeMaxRetry_SchedulesNextRetry()
    {
        var publisher = new FakeKafkaMessagePublisher
        {
            FailingTopics = ["identity.user-provisioned"]
        };
        var services = CreateServices(publisher, maxRetryCount: 3);
        using var provider = services.BuildServiceProvider();

        await EnqueueNotificationAsync(provider, Guid.CreateVersion7(), "hung", "hung@example.com");
        await DispatchOnceAsync(provider);

        Assert.Empty(publisher.PublishedMessages);

        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var outboxMessage = await dbContext.OutboxMessages.SingleAsync();

        Assert.Null(outboxMessage.ProcessedAt);
        Assert.Equal(1, outboxMessage.RetryCount);
        Assert.NotNull(outboxMessage.NextRetryAt);
        Assert.Equal("Publishing to identity.user-provisioned failed.", outboxMessage.Error);
    }

    [Fact]
    public async Task OutboxDispatcher_ClaimLease_PreventsImmediateReclaimOfSameMessage()
    {
        var services = CreateServices();
        using var provider = services.BuildServiceProvider();

        await EnqueueNotificationAsync(provider, Guid.CreateVersion7(), "hung", "hung@example.com");

        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var claimMethod = typeof(OutboxDispatcher)
            .GetMethod("ClaimDueMessagesAsync", BindingFlags.Static | BindingFlags.NonPublic)!;

        var firstClaimTask = (Task)claimMethod.Invoke(null, [dbContext, 20, CancellationToken.None])!;
        await firstClaimTask;
        var firstClaim = GetTaskResult(firstClaimTask);

        var secondClaimTask = (Task)claimMethod.Invoke(null, [dbContext, 20, CancellationToken.None])!;
        await secondClaimTask;
        var secondClaim = GetTaskResult(secondClaimTask);

        Assert.Single(firstClaim);
        Assert.Empty(secondClaim);
    }

    private static ServiceCollection CreateServices(
        FakeKafkaMessagePublisher? publisher = null,
        int maxRetryCount = 3)
    {
        var services = new ServiceCollection();
        var databaseName = Guid.CreateVersion7().ToString("N");
        services.AddLogging();
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));
        services.AddScoped<BaseDbContext>(sp => sp.GetRequiredService<IdentityDbContext>());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddSingleton<IKafkaMessagePublisher>(publisher ?? new FakeKafkaMessagePublisher());
        services.AddSingleton(sp => (FakeKafkaMessagePublisher)sp.GetRequiredService<IKafkaMessagePublisher>());
        services.AddSingleton(Options.Create(new IdentityUserSyncedOptions
        {
            Topic = "identity.user-provisioned",
            DeadLetterTopic = "identity.user-provisioned.dlt",
            MaxRetryCount = maxRetryCount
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

        return services;
    }

    private static async Task EnqueueNotificationAsync(
        ServiceProvider provider,
        Guid userId,
        string userName,
        string email)
    {
        using var scope = provider.CreateScope();
        var handler = new IdentityUserSyncedOutboxNotificationHandler(
            scope.ServiceProvider.GetRequiredService<IOutboxWriter>());

        await handler.Handle(
            IdentityUserSyncedOutboxNotification.Create(userId, userName, email),
            CancellationToken.None);

        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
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

    private static IReadOnlyCollection<object> GetTaskResult(Task task)
    {
        var resultProperty = task.GetType().GetProperty("Result", BindingFlags.Instance | BindingFlags.Public)!;
        return ((System.Collections.IEnumerable)resultProperty.GetValue(task)!)
            .Cast<object>()
            .ToArray();
    }

    private sealed class FakeKafkaMessagePublisher : IKafkaMessagePublisher
    {
        public List<(string Topic, string Key, object Message)> PublishedMessages { get; } = [];
        public HashSet<string> FailingTopics { get; init; } = [];

        public Task PublishAsync<TMessage>(string topic, string key, TMessage message, CancellationToken cancellationToken = default)
        {
            if (FailingTopics.Contains(topic))
                throw new InvalidOperationException($"Publishing to {topic} failed.");

            PublishedMessages.Add((topic, key, message!));
            return Task.CompletedTask;
        }
    }
}
