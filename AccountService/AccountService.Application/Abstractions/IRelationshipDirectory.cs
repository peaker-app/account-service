using Common.Domain.Results;

namespace AccountService.Application.Abstractions;

public interface IRelationshipDirectory
{
    Task<Result<ProfileRelationship>> GetAsync(Guid viewerId, Guid ownerId, CancellationToken cancellationToken);

    Task<Result<IReadOnlySet<Guid>>> FindBlockedAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken);
}
