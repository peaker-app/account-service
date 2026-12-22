using Common.Domain.Results;

namespace AccountService.Application.Abstractions;

public interface IRelationshipDirectory
{
    Task<Result<bool>> FollowsAsync(Guid viewerId, Guid ownerId, CancellationToken cancellationToken);
}
