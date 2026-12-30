namespace AccountService.Infrastructure.Messaging.Consumers;

internal sealed record ProfileModerationMessage(Guid MessageId, string TargetType, Guid TargetId, Guid OwnerUserId, bool Hide);
