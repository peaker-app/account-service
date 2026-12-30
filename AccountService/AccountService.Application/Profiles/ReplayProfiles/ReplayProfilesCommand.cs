using Common.Application.Messaging;

namespace AccountService.Application.Profiles.ReplayProfiles;

public sealed record ReplayProfilesCommand(int BatchSize) : ICommand<ProfileReplayResponse>
{
    public const int DefaultBatchSize = 200;
}
