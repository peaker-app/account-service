namespace AccountService.Infrastructure.ExternalServices;

internal sealed record RelationshipResource(Guid OwnerId, bool Follows, bool Blocked, bool BlockedByViewer = false);
