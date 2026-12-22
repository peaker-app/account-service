using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.Mappings;
using AccountService.Domain.Profiles;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.GetPublicProfile;

internal sealed class PublicProfileComposer(
    IRelationshipDirectory relationshipDirectory,
    IAvatarUrlSigner avatarUrlSigner)
{
    public async Task<PublicProfileResponse> ComposeAsync(
        Profile profile,
        Guid? requesterId,
        CancellationToken cancellationToken)
    {
        bool fullyVisible = profile.IsVisibleTo(requesterId)
            || await IsFollowerAsync(profile, requesterId, cancellationToken);

        return fullyVisible
            ? profile.ToPublicResponse(avatarUrlSigner)
            : profile.ToClosedCardResponse(avatarUrlSigner);
    }

    private async Task<bool> IsFollowerAsync(Profile profile, Guid? requesterId, CancellationToken cancellationToken)
    {
        if (!profile.NeedsFollowerCheckFor(requesterId))
        {
            return false;
        }

        Result<bool> follows = await relationshipDirectory.FollowsAsync(
            requesterId!.Value, profile.UserId, cancellationToken);

        return follows.IsSuccess && follows.Value;
    }
}
