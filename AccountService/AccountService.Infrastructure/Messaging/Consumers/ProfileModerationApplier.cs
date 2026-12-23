using AccountService.Application.Profiles.ApplyProfileModeration;
using AccountService.Infrastructure.Persistence;
using Common.Application.Abstractions;
using Common.Domain.Results;
using Common.Infrastructure.Persistence.Idempotency;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AccountService.Infrastructure.Messaging.Consumers;

internal sealed class ProfileModerationApplier(
    ISender sender,
    AccountDbContext dbContext,
    IDateTimeProvider dateTimeProvider)
{
    private const string ProfileTarget = "Profile";

    public async Task ApplyAsync(ProfileModerationMessage message, CancellationToken cancellationToken)
    {
        if (message.TargetType != ProfileTarget || message.TargetId != message.OwnerUserId
            || await dbContext.Set<ProcessedMessage>().AnyAsync(processed => processed.MessageId == message.MessageId, cancellationToken))
        {
            return;
        }

        Result result = await sender.Send(new ApplyProfileModerationCommand(message.OwnerUserId, message.Hide), cancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"No se pudo aplicar la moderación al perfil {message.OwnerUserId}: {result.Error.Code}.");
        }

        dbContext.Set<ProcessedMessage>().Add(new ProcessedMessage
        {
            MessageId = message.MessageId,
            ProcessedAtUtc = dateTimeProvider.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
