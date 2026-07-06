using MediatR;
using Platform.BuildingBlocks.Responses;
using Platform.Contracts.Messages.Identity;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;
using Platform.Identity.API.Application.Features.Users.Notifications;
using Platform.Identity.API.Infrastructure.Persistence.Inbox;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.Identity.API.Tests.Testing;
using Xunit;

namespace Platform.Identity.API.Tests.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;

public sealed class ProcessKeycloakUserRegisteredMessageHandlerTests
{
    [Fact]
    public async Task Handle_WhenMessageAlreadyProcessed_ReturnsSuccessWithoutChanges()
    {
        var unitOfWork = new FakeUnitOfWork();
        var userRepository = new FakeRepository<UserModel>();
        var inboxRepository = new FakeRepository<InboxMessageModel>(new InboxMessageModel
        {
            MessageId = Guid.CreateVersion7(),
            ConsumerGroup = "identity-api-keycloak-user-registered",
            MessageType = IdentityMessageTypes.IdentityUserRegistered,
            ProcessedAt = DateTime.UtcNow
        });
        unitOfWork.RegisterRepository(userRepository);
        unitOfWork.RegisterRepository(inboxRepository);
        IInboxStore inboxStore = new InboxStore(unitOfWork);
        var processedMessage = inboxRepository.Entities.Single();
        var command = new ProcessKeycloakUserRegisteredMessageCommand(
            processedMessage.MessageId,
            Guid.CreateVersion7(),
            "hung",
            "hung@example.com",
            DateTime.UtcNow,
            processedMessage.ConsumerGroup);
        var handler = new ProcessKeycloakUserRegisteredMessageHandler(unitOfWork, inboxStore);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, userRepository.AddCallCount);
        Assert.Equal(0, userRepository.UpdateCallCount);
        Assert.Empty(command.PreCommitEvents);
    }

    [Fact]
    public async Task Handle_WhenUserDoesNotExist_AddsUserAndQueuesOutboxEvent()
    {
        var identityId = Guid.CreateVersion7();
        var unitOfWork = new FakeUnitOfWork();
        var userRepository = new FakeRepository<UserModel>();
        var inboxRepository = new FakeRepository<InboxMessageModel>();
        unitOfWork.RegisterRepository(userRepository);
        unitOfWork.RegisterRepository(inboxRepository);
        IInboxStore inboxStore = new InboxStore(unitOfWork);
        var command = new ProcessKeycloakUserRegisteredMessageCommand(
            Guid.CreateVersion7(),
            identityId,
            "hung",
            "hung@example.com",
            DateTime.UtcNow,
            "identity-api-keycloak-user-registered",
            "Khanh",
            "Hung");
        var handler = new ProcessKeycloakUserRegisteredMessageHandler(unitOfWork, inboxStore);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, userRepository.AddCallCount);
        var createdUser = Assert.Single(userRepository.Entities);
        Assert.Equal(identityId, createdUser.IdentityId);
        Assert.Equal("Khanh", createdUser.FirstName);
        Assert.Equal("Hung", createdUser.LastName);

        var inbox = Assert.Single(inboxRepository.Entities);
        Assert.Equal(command.MessageId, inbox.MessageId);
        Assert.Equal(command.ConsumerGroup, inbox.ConsumerGroup);
        Assert.Equal(IdentityMessageTypes.IdentityUserRegistered, inbox.MessageType);

        var notification = Assert.IsType<IdentityUserSyncedOutboxNotification>(Assert.Single(command.PreCommitEvents));
        Assert.Equal(identityId, notification.Message.UserId);
        Assert.Equal("hung", notification.Message.UserName);
        Assert.Equal("Khanh", notification.Message.FirstName);
        Assert.Equal("Hung", notification.Message.LastName);
    }

    [Fact]
    public async Task Handle_WhenIdentityDataChanged_UpdatesUserAndQueuesOutboxEvent()
    {
        var identityId = Guid.CreateVersion7();
        var existingUser = IdentityFixtures.CreateUserModel(
            identityId: identityId,
            userName: "old-name",
            email: "old@example.com",
            firstName: "Old",
            lastName: "Name");
        var unitOfWork = new FakeUnitOfWork();
        var userRepository = new FakeRepository<UserModel>(existingUser);
        var inboxRepository = new FakeRepository<InboxMessageModel>();
        unitOfWork.RegisterRepository(userRepository);
        unitOfWork.RegisterRepository(inboxRepository);
        IInboxStore inboxStore = new InboxStore(unitOfWork);
        var command = new ProcessKeycloakUserRegisteredMessageCommand(
            Guid.CreateVersion7(),
            identityId,
            "new-name",
            "new@example.com",
            DateTime.UtcNow,
            "identity-api-keycloak-user-registered",
            "New",
            "Person");
        var handler = new ProcessKeycloakUserRegisteredMessageHandler(unitOfWork, inboxStore);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, userRepository.AddCallCount);
        Assert.Equal(1, userRepository.UpdateCallCount);
        Assert.Equal("new-name", existingUser.UserName);
        Assert.Equal("new@example.com", existingUser.Email);
        Assert.Equal("New", existingUser.FirstName);
        Assert.Equal("Person", existingUser.LastName);
        Assert.Single(command.PreCommitEvents);
    }
}
