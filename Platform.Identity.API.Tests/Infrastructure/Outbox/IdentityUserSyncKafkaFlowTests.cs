using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Platform.Application.Abstractions.Data;
using Platform.Contracts.Messages.Identity;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;
using Platform.Identity.API.Application.Features.Users.Notifications;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.Outbox;
using Platform.Identity.API.Tests.Testing;
using Platform.Infrastructure.Data;
using Platform.Messaging.Abstractions;
using Xunit;

namespace Platform.Identity.API.Tests.Infrastructure.Outbox;

public sealed class IdentityUserSyncKafkaFlowTests
{
    [Fact]
    public async Task SyncUserSession_ToOutbox_ToDispatcher_PublishesIdentityUserSyncedMessage()
    {
        var services = CreateServices();
        using var provider = services.BuildServiceProvider();
        var identityId = Guid.CreateVersion7();

        IdentityUserSyncedOutboxNotification notification;
        using (var scope = provider.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var handler = new SyncUserSessionHandler(
                new FakeUserContext
                {
                    UserId = identityId,
                    UserName = "hung",
                    Email = "hung@example.com"
                },
                unitOfWork);
            var command = new SyncUserSessionCommand();

            var result = await handler.Handle(command, CancellationToken.None);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            notification = Assert.IsType<IdentityUserSyncedOutboxNotification>(Assert.Single(command.PreCommitEvents));
        }

        using (var scope = provider.CreateScope())
        {
            var notificationHandler = new IdentityUserSyncedOutboxNotificationHandler(
                scope.ServiceProvider.GetRequiredService<IOutboxWriter>());

            await notificationHandler.Handle(notification, CancellationToken.None);

            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }

        using (var scope = provider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            Assert.Equal(1, await dbContext.Users.CountAsync());
            var outboxMessage = await dbContext.OutboxMessages.SingleAsync();
            Assert.Equal(IdentityMessageTypes.IdentityUserSynced, outboxMessage.MessageType);
            Assert.Null(outboxMessage.ProcessedAt);
        }

        await DispatchOnceAsync(provider);

        var publisher = provider.GetRequiredService<FakeKafkaMessagePublisher>();
        var published = Assert.Single(publisher.PublishedMessages);
        Assert.Equal("identity.user-provisioned", published.Topic);
        var payload = Assert.IsType<IdentityUserSynced>(published.Message);
        Assert.Equal(identityId, payload.UserId);
        Assert.Equal("hung", payload.UserName);
        Assert.Equal("hung@example.com", payload.Email);
        Assert.NotEqual(Guid.Empty, payload.MessageId);

        using var verifyScope = provider.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var processedOutboxMessage = await verifyDbContext.OutboxMessages.SingleAsync();
        Assert.NotNull(processedOutboxMessage.ProcessedAt);
        Assert.Null(processedOutboxMessage.NextRetryAt);
        Assert.Null(processedOutboxMessage.Error);
    }

    private static ServiceCollection CreateServices(FakeKafkaMessagePublisher? publisher = null)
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
            MaxRetryCount = 3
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

    private sealed class FakeKafkaMessagePublisher : IKafkaMessagePublisher
    {
        public List<(string Topic, string Key, object Message)> PublishedMessages { get; } = [];

        public Task PublishAsync<TMessage>(string topic, string key, TMessage message, CancellationToken cancellationToken = default)
        {
            PublishedMessages.Add((topic, key, message!));
            return Task.CompletedTask;
        }
    }
}
