using MediatR;
using Application.Abstractions.Data;
using Application.Messaging;
using BuildingBlocks.Responses;
using Contracts.Messages.Identity;
using Identity.API.Application.Abstractions.Messaging;
using Identity.API.Application.Features.Users.Mappers;
using Identity.API.Application.Features.Users.Notifications;
using Identity.API.Application.Features.UserProfiles.Mappers;
using Identity.API.Domain;
using Identity.API.Infrastructure.Persistence.Models;

namespace Identity.API.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;

public sealed class ProcessKeycloakUserRegisteredMessageHandler : ICommandHandler<ProcessKeycloakUserRegisteredMessageCommand>
{
    private readonly IInboxStore _inboxStore;
    private readonly IUnitOfWork _unitOfWork;

    public ProcessKeycloakUserRegisteredMessageHandler(IUnitOfWork unitOfWork, IInboxStore inboxStore)
    {
        _unitOfWork = unitOfWork;
        _inboxStore = inboxStore;
    }

    public async Task<Result<Unit>> Handle(ProcessKeycloakUserRegisteredMessageCommand command, CancellationToken cancellationToken)
    {
        if (await _inboxStore.ExistsAsync(command.MessageId, command.ConsumerGroup, cancellationToken))
            return Result<Unit>.Success(Unit.Value);

        var repository = _unitOfWork.GetRepository<UserModel>();
        var userModel = await repository.FindAsync(x => x.IdentityId == command.IdentityId, false, cancellationToken);

        User user;
        var shouldPublishUserSyncedEvent = false;
        if (userModel is null)
        {
            user = User.Create(command.IdentityId, command.UserName, command.Email, command.FirstName, command.LastName);
            var persistentUserModel = user.ToPersistence();

            var profile = new UserProfile(
                persistentUserModel.Id,
                command.UserName,
                null,
                null,
                null,
                null,
                null);

            persistentUserModel.Profile = profile.ToPersistence();

            await repository.AddAsync(persistentUserModel, cancellationToken);
            shouldPublishUserSyncedEvent = true;
        }
        else
        {
            user = userModel.ToDomain();
            if (user.UserName != command.UserName
                || user.Email != command.Email
                || user.FirstName != NormalizeName(command.FirstName)
                || user.LastName != NormalizeName(command.LastName))
            {
                user.SyncIdentity(command.UserName, command.Email, command.FirstName, command.LastName);
                userModel.ApplyIdentityState(user);
                repository.Update(userModel);
                shouldPublishUserSyncedEvent = true;
            }
        }

        await _inboxStore.MarkProcessedAsync(
            command.MessageId,
            command.ConsumerGroup,
            IdentityMessageTypes.IdentityUserRegistered,
            cancellationToken);

        if (shouldPublishUserSyncedEvent)
        {
            command.PreCommitEvents.Add(
                IdentityUserSyncedOutboxNotification.Create(user.IdentityId, user.UserName, user.Email, user.FirstName, user.LastName));
        }

        return Result<Unit>.Success(Unit.Value);
    }

    private static string? NormalizeName(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
