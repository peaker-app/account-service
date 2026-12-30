using System.Collections.Concurrent;
using AccountService.Application.Abstractions;
using AccountService.Domain.Profiles;
using Common.Domain.Results;

namespace AccountService.IntegrationTests.Fakes;

internal sealed class FakeRelationshipDirectory : IRelationshipDirectory
{
    private readonly ConcurrentDictionary<(Guid Viewer, Guid Owner), bool> _follows = new();
    private readonly ConcurrentDictionary<(Guid Viewer, Guid Owner), bool> _blocks = new();
    private readonly ConcurrentDictionary<(Guid Blocker, Guid Blocked), bool> _blockers = new();
    private readonly ConcurrentDictionary<Guid, bool> _unreachableOwners = new();

    public void Follow(Guid viewerId, Guid ownerId) => _follows[(viewerId, ownerId)] = true;

    public void Block(Guid blockerId, Guid blockedId)
    {
        _blocks[(blockerId, blockedId)] = true;
        _blocks[(blockedId, blockerId)] = true;
        _blockers[(blockerId, blockedId)] = true;
    }

    public void MakeUnreachableFor(Guid ownerId) => _unreachableOwners[ownerId] = true;

    public Task<Result<ProfileRelationship>> GetAsync(Guid viewerId, Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(_unreachableOwners.ContainsKey(ownerId)
            ? Result.Failure<ProfileRelationship>(ProfileErrors.RelationshipDirectoryUnavailable)
            : Result.Success(new ProfileRelationship(
                _follows.ContainsKey((viewerId, ownerId)),
                _blocks.ContainsKey((viewerId, ownerId)),
                _blockers.ContainsKey((viewerId, ownerId)))));

    public Task<Result<IReadOnlySet<Guid>>> FindBlockedAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        if (ownerIds.Any(_unreachableOwners.ContainsKey))
        {
            return Task.FromResult(Result.Failure<IReadOnlySet<Guid>>(ProfileErrors.RelationshipDirectoryUnavailable));
        }

        IReadOnlySet<Guid> blocked = ownerIds.Where(ownerId => _blocks.ContainsKey((viewerId, ownerId))).ToHashSet();

        return Task.FromResult(Result.Success(blocked));
    }
}
