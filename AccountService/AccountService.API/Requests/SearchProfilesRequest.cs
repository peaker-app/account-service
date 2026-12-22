using AccountService.Application.Profiles.SearchProfiles;
using Common.Application.Pagination;

namespace AccountService.API.Requests;

public sealed record SearchProfilesRequest(string? Q, int Page = PageRequest.MinPage, int Size = PageRequest.DefaultSize)
{
    public SearchProfilesQuery ToQuery() => new(Q, new PageRequest(Page, Size));
}
