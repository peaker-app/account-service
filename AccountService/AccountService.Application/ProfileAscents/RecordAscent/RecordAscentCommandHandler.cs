using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Domain.Results;
using Microsoft.Extensions.Logging;

namespace AccountService.Application.ProfileAscents.RecordAscent;

internal sealed class RecordAscentCommandHandler(
    IProfileRepository profileRepository,
    IProfileAscentRepository ascentRepository,
    AscentProjection projection,
    ILogger<RecordAscentCommandHandler> logger) : ICommandHandler<RecordAscentCommand>
{
    public async Task<Result> Handle(RecordAscentCommand command, CancellationToken cancellationToken)
    {
        Profile? profile = await profileRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (profile is null)
        {
            logger.LogWarning(
                "Discarded ascent {AscentId}: no profile exists for user {UserId}",
                command.AscentId,
                command.UserId);

            return Result.Success();
        }

        Result<ProfileAscentValues> values = Read(command);

        return values.IsFailure
            ? Result.Failure(values.Error)
            : await ProjectAsync(profile, command, values.Value, cancellationToken);
    }

    private static Result<ProfileAscentValues> Read(RecordAscentCommand command)
    {
        Result<PeakSnapshot> peak = PeakSnapshot.Create(
            command.PeakId, command.PeakName, command.PeakAltitudeMeters);

        if (peak.IsFailure)
        {
            return peak.Error;
        }

        Result<AscentVisibility> visibility = AscentVisibilities.Parse(command.Visibility);

        return visibility.IsFailure
            ? visibility.Error
            : new ProfileAscentValues(peak.Value, new ProfileAscentChange(
                command.AscentDate, visibility.Value, command.ModerationHidden, command.OccurredAtUtc));
    }

    private async Task<Result> ProjectAsync(
        Profile profile,
        RecordAscentCommand command,
        ProfileAscentValues values,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<ProfileAscent> ascents =
            await ascentRepository.GetByProfileAsync(profile.Id, cancellationToken);

        ProfileAscent? existing = ascents.FirstOrDefault(ascent => ascent.AscentId == command.AscentId);

        Result<ProfileAscent> record = existing is null
            ? AddRecord(new ProfileAscentDraft(
                profile.Id, command.AscentId, values.Peak, values.Change.AscentDate, values.Change.Visibility))
            : existing;

        if (record.IsFailure)
        {
            return Result.Failure(record.Error);
        }

        record.Value.ApplyRegistration(values.Peak, values.Change);

        await projection.SaveAsync(
            profile, existing is null ? [.. ascents, record.Value] : ascents, cancellationToken);
        await projection.ReconcileAsync(profile, command.AscentId, cancellationToken);

        return Result.Success();
    }

    private Result<ProfileAscent> AddRecord(ProfileAscentDraft draft)
    {
        Result<ProfileAscent> record = ProfileAscent.Create(draft);

        if (record.IsSuccess)
        {
            ascentRepository.Add(record.Value);
        }

        return record;
    }

    private sealed record ProfileAscentValues(PeakSnapshot Peak, ProfileAscentChange Change);
}
