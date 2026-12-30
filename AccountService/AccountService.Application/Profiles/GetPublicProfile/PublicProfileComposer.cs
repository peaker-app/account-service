using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.Mappings;
using AccountService.Domain.Profiles;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.GetPublicProfile;

internal sealed class PublicProfileComposer(
    IRelationshipDirectory relationshipDirectory,
    IAvatarUrlSigner avatarUrlSigner)
{
    public async Task<Result<PublicProfileResponse>> ComposeAsync(
        Profile profile,
        Guid? requesterId,
        CancellationToken cancellationToken)
    {
        if (profile.IsHiddenFrom(requesterId))
        {
            return Result.Failure<PublicProfileResponse>(ProfileErrors.NotFound(profile.UserId));
        }

        ProfileRelationship relationship = await ResolveRelationshipAsync(profile, requesterId, cancellationToken);

        if (relationship.BlockedByViewer)
        {
            return profile.ToBlockedCardResponse(avatarUrlSigner);
        }

        if (relationship.Blocked)
        {
            return Result.Failure<PublicProfileResponse>(ProfileErrors.NotFound(profile.UserId));
        }

        return profile.IsVisibleTo(requesterId) || relationship.Follows
            ? profile.ToPublicResponse(avatarUrlSigner)
            : profile.ToClosedCardResponse(avatarUrlSigner);
    }

    private async Task<ProfileRelationship> ResolveRelationshipAsync(
        Profile profile,
        Guid? requesterId,
        CancellationToken cancellationToken)
    {
        if (!profile.NeedsRelationshipCheckFor(requesterId))
        {
            return ProfileRelationship.Stranger;
        }

        Result<ProfileRelationship> relationship = await relationshipDirectory.GetAsync(
            requesterId!.Value, profile.UserId, cancellationToken);

        return relationship.IsSuccess ? relationship.Value : ProfileRelationship.Stranger;
    }
}
