using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.Mappings;
using AccountService.Application.Profiles.SearchProfiles;
using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.GetProfileCards;

internal sealed class GetProfileCardsQueryHandler(
    IProfileSearchReader searchReader,
    IAvatarUrlSigner avatarUrlSigner) : IQueryHandler<GetProfileCardsQuery, IReadOnlyList<ProfileCardResponse>>
{
    public async Task<Result<IReadOnlyList<ProfileCardResponse>>> Handle(
        GetProfileCardsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.UserIds.Count > ProfileSearch.MaxCardIds)
        {
            return Result.Failure<IReadOnlyList<ProfileCardResponse>>(ProfileErrors.CardsTooManyIds);
        }

        if (query.UserIds.Count == 0)
        {
            return Result.Success<IReadOnlyList<ProfileCardResponse>>([]);
        }

        IReadOnlyList<ProfileCardRow> rows = await searchReader.FindCardsAsync(query.UserIds, cancellationToken);

        return Result.Success<IReadOnlyList<ProfileCardResponse>>(
            [.. rows.Select(row => row.ToCardResponse(avatarUrlSigner))]);
    }
}
