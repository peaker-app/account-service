using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.Mappings;
using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.SearchProfiles;

internal sealed class SearchProfilesQueryHandler(
    IProfileSearchReader searchReader,
    IRelationshipDirectory relationshipDirectory,
    IAvatarUrlSigner avatarUrlSigner) : IQueryHandler<SearchProfilesQuery, PagedResult<ProfileCardResponse>>
{
    public async Task<Result<PagedResult<ProfileCardResponse>>> Handle(
        SearchProfilesQuery query,
        CancellationToken cancellationToken)
    {
        Result valid = Validate(query);

        if (valid.IsFailure)
        {
            return Result.Failure<PagedResult<ProfileCardResponse>>(valid.Error);
        }

        PagedResult<ProfileCardRow> rows = await searchReader.SearchAsync(TermOf(query), query.Page, cancellationToken);
        IReadOnlySet<Guid> blocked = await FindBlockedAsync(query.RequesterId, rows.Items, cancellationToken);

        return new PagedResult<ProfileCardResponse>(
            [.. rows.Items.Where(row => !blocked.Contains(row.UserId)).Select(row => row.ToCardResponse(avatarUrlSigner))],
            rows.Page,
            rows.Size,
            rows.TotalCount);
    }

    private static string TermOf(SearchProfilesQuery query) => query.Term?.Trim() ?? string.Empty;

    private static Result Validate(SearchProfilesQuery query) =>
        TermOf(query).Length is < ProfileSearch.MinTermLength or > ProfileSearch.MaxTermLength
            ? Result.Failure(ProfileErrors.SearchQueryInvalid)
            : query.Page.Validate();

    private async Task<IReadOnlySet<Guid>> FindBlockedAsync(
        Guid? requesterId,
        IReadOnlyList<ProfileCardRow> rows,
        CancellationToken cancellationToken)
    {
        Guid[] others = [.. rows.Select(row => row.UserId).Where(userId => userId != requesterId)];

        if (requesterId is not { } viewerId || others.Length == 0)
        {
            return new HashSet<Guid>();
        }

        Result<IReadOnlySet<Guid>> blocked = await relationshipDirectory.FindBlockedAsync(viewerId, others, cancellationToken);

        return blocked.IsSuccess ? blocked.Value : new HashSet<Guid>();
    }
}
