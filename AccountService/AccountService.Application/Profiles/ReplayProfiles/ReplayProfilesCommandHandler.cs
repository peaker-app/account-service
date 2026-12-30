using AccountService.Domain.Profiles;
using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.ReplayProfiles;

internal sealed class ReplayProfilesCommandHandler(
    IProfileRepository profileRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<ReplayProfilesCommand, ProfileReplayResponse>
{
    public async Task<Result<ProfileReplayResponse>> Handle(
        ReplayProfilesCommand command,
        CancellationToken cancellationToken)
    {
        int republished = 0;
        IReadOnlyList<Profile> batch;

        do
        {
            batch = await profileRepository.ListPageAsync(republished, command.BatchSize, cancellationToken);
            republished += await RepublishAsync(batch, cancellationToken);
        }
        while (batch.Count == command.BatchSize);

        return new ProfileReplayResponse(republished);
    }

    private async Task<int> RepublishAsync(IReadOnlyList<Profile> batch, CancellationToken cancellationToken)
    {
        foreach (Profile profile in batch)
        {
            profile.Republish();
        }

        if (batch.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return batch.Count;
    }
}
