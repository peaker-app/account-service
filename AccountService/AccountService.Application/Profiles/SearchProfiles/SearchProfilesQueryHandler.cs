using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.Mappings;
using AccountService.Domain.Profiles;
using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.SearchProfiles;

internal sealed class SearchProfilesQueryHandler(
    IProfileSearchReader searchReader,
    IAvatarUrlSigner avatarUrlSigner) : IQueryHandler<SearchProfilesQuery, PagedResult<ProfileCardResponse>>
{
    public async Task<Result<PagedResult<ProfileCardResponse>>> Handle(
        SearchProfilesQuery query,
        CancellationToken cancellationToken)
    {
        string term = query.Term?.Trim() ?? string.Empty;

        if (term.Length is < ProfileSearch.MinTermLength or > ProfileSearch.MaxTermLength)
        {
            return Result.Failure<PagedResult<ProfileCardResponse>>(ProfileErrors.SearchQueryInvalid);
        }

        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ProfileCardResponse>>(page.Error);
        }

        PagedResult<ProfileCardRow> rows = await searchReader.SearchAsync(term, query.Page, cancellationToken);

        return new PagedResult<ProfileCardResponse>(
            [.. rows.Items.Select(row => row.ToCardResponse(avatarUrlSigner))],
            rows.Page,
            rows.Size,
            rows.TotalCount);
    }
}
