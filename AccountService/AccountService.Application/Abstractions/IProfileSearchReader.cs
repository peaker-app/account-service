using AccountService.Application.Profiles.SearchProfiles;
using Common.Application.Pagination;

namespace AccountService.Application.Abstractions;

public interface IProfileSearchReader
{
    Task<PagedResult<ProfileCardRow>> SearchAsync(string term, PageRequest page, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProfileCardRow>> FindCardsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);
}
