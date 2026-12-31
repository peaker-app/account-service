using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.ProfileAscents.SyncAscent;

internal sealed class SyncAscentCommandHandler(
    IProfileRepository profileRepository,
    IProfileAscentRepository ascentRepository,
    AscentProjection projection) : ICommandHandler<SyncAscentCommand>
{
    public async Task<Result> Handle(SyncAscentCommand command, CancellationToken cancellationToken)
    {
        Result<AscentVisibility> visibility = AscentVisibilities.Parse(command.Visibility);

        if (visibility.IsFailure)
        {
            return Result.Failure(visibility.Error);
        }

        ProfileAscentChange change = new(
            command.AscentDate, visibility.Value, command.ModerationHidden, command.OccurredAtUtc);

        ProfileAscent? record = await ascentRepository.GetByAscentIdAsync(command.AscentId, cancellationToken);
        Profile? profile = await profileRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (profile is null)
        {
            return record is null ? Result.Success() : Result.Failure(ProfileErrors.NotFound(command.UserId));
        }

        await (record is null
            ? RememberAsync(profile, command.AscentId, change, cancellationToken)
            : ApplyAsync(profile, record, change, cancellationToken));

        return Result.Success();
    }

    private async Task ApplyAsync(
        Profile profile,
        ProfileAscent record,
        ProfileAscentChange change,
        CancellationToken cancellationToken)
    {
        record.Apply(change);

        await projection.SaveAsync(
            profile, await ascentRepository.GetByProfileAsync(profile.Id, cancellationToken), cancellationToken);
    }

    private async Task RememberAsync(
        Profile profile,
        Guid ascentId,
        ProfileAscentChange change,
        CancellationToken cancellationToken)
    {
        await projection.RememberAsync(ascentId, known => known.Apply(change), cancellationToken);
        await projection.ReconcileAsync(profile, ascentId, cancellationToken);
    }
}
