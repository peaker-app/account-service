using System.Collections.Concurrent;
using AccountService.Application.Abstractions;
using AccountService.Domain.Profiles;
using Common.Domain.Results;

namespace AccountService.IntegrationTests.Fakes;

internal sealed class FakeRelationshipDirectory : IRelationshipDirectory
{
    private readonly ConcurrentDictionary<(Guid Viewer, Guid Owner), bool> _follows = new();
    private readonly ConcurrentDictionary<Guid, bool> _unreachableOwners = new();

    public void Follow(Guid viewerId, Guid ownerId) => _follows[(viewerId, ownerId)] = true;

    public void MakeUnreachableFor(Guid ownerId) => _unreachableOwners[ownerId] = true;

    public Task<Result<bool>> FollowsAsync(Guid viewerId, Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(_unreachableOwners.ContainsKey(ownerId)
            ? Result.Failure<bool>(ProfileErrors.RelationshipDirectoryUnavailable)
            : Result.Success(_follows.ContainsKey((viewerId, ownerId))));
}
