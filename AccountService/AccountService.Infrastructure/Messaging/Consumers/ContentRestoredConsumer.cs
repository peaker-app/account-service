using Common.Contracts.Moderation;
using MassTransit;

namespace AccountService.Infrastructure.Messaging.Consumers;

internal sealed class ContentRestoredConsumer(ProfileModerationApplier applier) : IConsumer<ContentRestored>
{
    public Task Consume(ConsumeContext<ContentRestored> context) =>
        applier.ApplyAsync(
            new ProfileModerationMessage(
                context.Message.MessageId,
                context.Message.TargetType,
                context.Message.TargetId,
                context.Message.OwnerUserId,
                Hide: false),
            context.CancellationToken);
}
