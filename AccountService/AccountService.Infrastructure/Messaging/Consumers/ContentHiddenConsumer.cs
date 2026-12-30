using Common.Contracts.Moderation;
using MassTransit;

namespace AccountService.Infrastructure.Messaging.Consumers;

internal sealed class ContentHiddenConsumer(ProfileModerationApplier applier) : IConsumer<ContentHidden>
{
    public Task Consume(ConsumeContext<ContentHidden> context) =>
        applier.ApplyAsync(
            new ProfileModerationMessage(
                context.Message.MessageId,
                context.Message.TargetType,
                context.Message.TargetId,
                context.Message.OwnerUserId,
                Hide: true),
            context.CancellationToken);
}
