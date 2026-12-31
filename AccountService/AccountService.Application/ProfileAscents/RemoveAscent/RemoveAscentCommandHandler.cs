using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.ProfileAscents.RemoveAscent;

internal sealed class RemoveAscentCommandHandler(
    IProfileRepository profileRepository,
    IProfileAscentRepository ascentRepository,
    AscentProjection projection) : ICommandHandler<RemoveAscentCommand>
{
    public async Task<Result> Handle(RemoveAscentCommand command, CancellationToken cancellationToken)
    {
        await projection.RememberAsync(
            command.AscentId, known => known.MarkDeleted(command.OccurredAtUtc), cancellationToken);

        Profile? profile = await profileRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (profile is null)
        {
            return await ascentRepository.ExistsByAscentIdAsync(command.AscentId, cancellationToken)
                ? Result.Failure(ProfileErrors.NotFound(command.UserId))
                : Result.Success();
        }

        await projection.ReconcileAsync(profile, command.AscentId, cancellationToken);

        return Result.Success();
    }
}
