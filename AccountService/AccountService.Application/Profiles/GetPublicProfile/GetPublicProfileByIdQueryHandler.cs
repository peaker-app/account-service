using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.GetPublicProfile;

internal sealed class GetPublicProfileByIdQueryHandler(
    IProfileRepository profileRepository,
    PublicProfileComposer composer)
    : IQueryHandler<GetPublicProfileByIdQuery, PublicProfileResponse>
{
    public async Task<Result<PublicProfileResponse>> Handle(
        GetPublicProfileByIdQuery query,
        CancellationToken cancellationToken)
    {
        Profile? profile = await profileRepository.GetByUserIdAsync(query.TargetUserId, cancellationToken);

        return profile is null
            ? Result.Failure<PublicProfileResponse>(ProfileErrors.NotFound(query.TargetUserId))
            : await composer.ComposeAsync(profile, query.RequesterId, cancellationToken);
    }
}
