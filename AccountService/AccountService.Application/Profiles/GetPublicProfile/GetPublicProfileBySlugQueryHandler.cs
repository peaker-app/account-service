using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.GetPublicProfile;

internal sealed class GetPublicProfileBySlugQueryHandler(
    IProfileRepository profileRepository,
    PublicProfileComposer composer)
    : IQueryHandler<GetPublicProfileBySlugQuery, PublicProfileResponse>
{
    public async Task<Result<PublicProfileResponse>> Handle(
        GetPublicProfileBySlugQuery query,
        CancellationToken cancellationToken)
    {
        Profile? profile = await profileRepository.GetBySlugAsync(query.Slug, cancellationToken);

        return profile is null
            ? Result.Failure<PublicProfileResponse>(ProfileErrors.NotFoundBySlug(query.Slug))
            : await composer.ComposeAsync(profile, query.RequesterId, cancellationToken);
    }
}
