using System.Linq.Expressions;
using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Mappers;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.Users.Queries.GetAll;

public sealed class GetAllUsersHandler : IQueryHandler<GetAllUsersQuery, PagedResult<UserResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllUsersHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PagedResult<UserResponse>>> Handle(GetAllUsersQuery query, CancellationToken cancellationToken)
    {
        Expression<Func<UserModel, bool>>? filter = null;
        
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim().ToLower();
            filter = x => x.Email.ToLower().Contains(search) || 
                          x.UserName.ToLower().Contains(search) || 
                          (x.FirstName != null && x.FirstName.ToLower().Contains(search)) || 
                          (x.LastName != null && x.LastName.ToLower().Contains(search));
        }

        var users = await _unitOfWork
            .GetRepository<UserModel>()
            .GetPagedAsync(
                query.Page,
                query.PageSize,
                filter,
                orderBy: x => x.CreatedAt,
                isDescending: true,
                cancellationToken: cancellationToken);

        var pagedResult = new PagedResult<UserResponse>
        {
            Items = users.Items.Select(x => x.ToResponse()).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = users.TotalCount
        };

        return Result<PagedResult<UserResponse>>.Success(pagedResult);
    }
}
