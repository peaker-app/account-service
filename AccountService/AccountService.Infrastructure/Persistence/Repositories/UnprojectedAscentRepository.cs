using AccountService.Domain.ProfileAscents;
using Microsoft.EntityFrameworkCore;

namespace AccountService.Infrastructure.Persistence.Repositories;

internal sealed class UnprojectedAscentRepository(AccountDbContext context) : IUnprojectedAscentRepository
{
    public Task<UnprojectedAscent?> GetAsync(Guid ascentId, CancellationToken cancellationToken) =>
        context.UnprojectedAscents.FirstOrDefaultAsync(ascent => ascent.Id == ascentId, cancellationToken);

    public void Add(UnprojectedAscent ascent) => context.UnprojectedAscents.Add(ascent);

    public void Remove(UnprojectedAscent ascent) => context.UnprojectedAscents.Remove(ascent);
}
