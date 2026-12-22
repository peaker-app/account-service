using AccountService.Application.Collections.SyncCollectionPeak;
using AccountService.Application.ProfileAscents.SyncPeakName;
using AccountService.Infrastructure.ExternalServices;
using AccountService.Infrastructure.Persistence;
using Common.Application.Abstractions;
using Common.Contracts.Peaks;
using Common.Domain.Results;
using Common.Infrastructure.Persistence.Idempotency;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AccountService.Infrastructure.Messaging.Consumers;

internal sealed class PeakUpdatedConsumer(
    ISender sender,
    AccountDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IMemoryCache cache) : IConsumer<PeakUpdated>
{
    public async Task Consume(ConsumeContext<PeakUpdated> context)
    {
        PeakUpdated message = context.Message;
        CancellationToken cancellationToken = context.CancellationToken;

        CachingPeakCatalog.Evict(cache, message.PeakId);

        if (await IsAlreadyProcessedAsync(message.MessageId, cancellationToken))
        {
            return;
        }

        EnsureSucceeded(
            await sender.Send(new SyncPeakNameCommand(message.PeakId, message.Name, message.AltitudeM), cancellationToken),
            message.PeakId);
        EnsureSucceeded(
            await sender.Send(new SyncCollectionPeakCommand(message.PeakId, message.Name, message.AltitudeM), cancellationToken),
            message.PeakId);

        dbContext.Set<ProcessedMessage>().Add(new ProcessedMessage
        {
            MessageId = message.MessageId,
            ProcessedAtUtc = dateTimeProvider.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureSucceeded(Result result, Guid peakId)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"No se pudo sincronizar el pico {peakId}: {result.Error.Code}.");
        }
    }

    private Task<bool> IsAlreadyProcessedAsync(Guid messageId, CancellationToken cancellationToken) =>
        dbContext.Set<ProcessedMessage>().AnyAsync(message => message.MessageId == messageId, cancellationToken);
}
