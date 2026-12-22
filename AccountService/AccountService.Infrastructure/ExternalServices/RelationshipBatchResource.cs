namespace AccountService.Infrastructure.ExternalServices;

internal sealed record RelationshipBatchResource(Guid ViewerId, IReadOnlyCollection<Guid> OwnerIds);
