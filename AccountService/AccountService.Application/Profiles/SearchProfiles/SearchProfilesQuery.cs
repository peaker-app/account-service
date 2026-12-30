using Common.Application.Messaging;
using Common.Application.Pagination;

namespace AccountService.Application.Profiles.SearchProfiles;

public sealed record SearchProfilesQuery(string? Term, PageRequest Page, Guid? RequesterId) : IQuery<PagedResult<ProfileCardResponse>>;
