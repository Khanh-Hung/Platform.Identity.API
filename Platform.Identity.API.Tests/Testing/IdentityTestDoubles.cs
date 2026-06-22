using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Storage;
using MediatR;
using Platform.Application.Abstractions.Data;
using Platform.BuildingBlocks.Responses;
using Platform.Domain.Common;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Infrastructure.Persistence.Models;
using Platform.SystemContext.Abstractions;

namespace Platform.Identity.API.Tests.Testing;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    public int SaveChangesCallCount { get; private set; }
    public bool HasActiveTransaction => false;

    public void RegisterRepository<T>(FakeRepository<T> repository) where T : Entity
    {
        _repositories[typeof(T)] = repository;
    }

    public IGenericRepository<T> GetRepository<T>() where T : Entity
    {
        if (_repositories.TryGetValue(typeof(T), out var repository))
        {
            return (IGenericRepository<T>)repository;
        }

        throw new NotSupportedException($"Repository for {typeof(T).Name} is not registered.");
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}

internal sealed class FakeRepository<T> : IGenericRepository<T> where T : Entity
{
    private readonly List<T> _entities = [];

    public FakeRepository(params T[] entities)
    {
        _entities.AddRange(entities);
    }

    public int AddCallCount { get; private set; }
    public int UpdateCallCount { get; private set; }
    public IReadOnlyList<T> Entities => _entities;

    public Task<T?> FindAsync(Expression<Func<T, bool>> predicate, bool asNoTracking = true, CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
    {
        var compiled = predicate.Compile();
        return Task.FromResult(_entities.FirstOrDefault(compiled));
    }

    public Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        AddCallCount++;
        _entities.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(T entity)
    {
        UpdateCallCount++;
    }

    public Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes) => throw new NotSupportedException();
    public Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes) => throw new NotSupportedException();
    public Task<List<T>> GetAllAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes) => throw new NotSupportedException();
    public Task<PagedResult<T>> GetPagedAsync(int page, int pageSize, Expression<Func<T, bool>>? filter = null, Expression<Func<T, object>>? orderBy = null, bool isDescending = false, CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes) => throw new NotSupportedException();
    public void Remove(T entity) => throw new NotSupportedException();
    public Task<int> DeleteRangeAsync(Expression<Func<T, bool>> predicate) => throw new NotSupportedException();
    public Task<int> DeleteInBatchesAsync(Expression<Func<T, bool>> predicate, Expression<Func<T, DateTime>> orderBy, Expression<Func<T, Guid>> keySelector, int batchSize = 100) => throw new NotSupportedException();
    public IQueryable<T> GetQueryable() => _entities.AsQueryable();
    public Task<int> TotalAsync(Expression<Func<T, bool>> predicate) => throw new NotSupportedException();
}

internal sealed class FakeUserContext : IUserContext
{
    public Guid? UserId { get; init; }
    public string? Email { get; init; }
    public string? UserName { get; init; }
    public IReadOnlyCollection<string> Roles { get; } = [];
    public bool IsAuthenticated { get; init; } = true;
    public bool IsInRole(string role) => false;
}

internal sealed class FakeUserReadService : IUserReadService
{
    public UserResponse? UserById { get; init; }
    public CurrentUserResponse? CurrentUser { get; init; }
    public UserEmailProfile? EmailProfile { get; init; }

    public Task<UserResponse?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(UserById);
    }

    public Task<CurrentUserResponse?> GetCurrentUserAsync(Guid identityId, CancellationToken cancellationToken)
    {
        return Task.FromResult(CurrentUser);
    }

    public Task<UserEmailProfile?> GetUserEmailProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(EmailProfile);
    }
}

internal sealed class FakeKeycloakAdminClient : IKeycloakAdminClient
{
    public Guid? LastUserId { get; private set; }
    public string? LastRoleName { get; private set; }

    public Task AssignRealmRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken)
    {
        LastUserId = userId;
        LastRoleName = roleName;
        return Task.CompletedTask;
    }

    public Task SetUserAttributeAsync(Guid userId, string attributeName, string value, CancellationToken cancellationToken)
    {
        LastUserId = userId;
        return Task.CompletedTask;
    }

    public Task<List<string>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(new List<string>());
    }
}

internal sealed class FakeSender : ISender
{
    public Result<UserResponse> SyncUserSessionResult { get; init; } = Result<UserResponse>.Success(new UserResponse
    {
        Id = Guid.NewGuid(),
        IdentityId = Guid.NewGuid(),
        UserName = "hung",
        Email = "hung@example.com"
    });
    public int SyncUserSessionCallCount { get; private set; }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        if (request is SyncUserSessionCommand)
        {
            SyncUserSessionCallCount++;
            return Task.FromResult((TResponse)(object)SyncUserSessionResult);
        }

        throw new NotSupportedException($"Request {request.GetType().Name} is not supported.");
    }

    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
    {
        throw new NotSupportedException($"Request {request?.GetType().Name ?? typeof(TRequest).Name} is not supported.");
    }

    public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}

internal static class IdentityFixtures
{
    public static UserModel CreateUserModel(
        Guid? id = null,
        Guid? identityId = null,
        string userName = "hung",
        string email = "hung@example.com",
        string? firstName = null,
        string? lastName = null)
    {
        return new UserModel(id ?? Guid.NewGuid())
        {
            IdentityId = identityId ?? Guid.NewGuid(),
            UserName = userName,
            Email = email,
            FirstName = firstName,
            LastName = lastName
        };
    }
}
