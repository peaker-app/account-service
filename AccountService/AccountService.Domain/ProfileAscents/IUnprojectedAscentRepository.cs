namespace AccountService.Domain.ProfileAscents;

public interface IUnprojectedAscentRepository
{
    Task<UnprojectedAscent?> GetAsync(Guid ascentId, CancellationToken cancellationToken);

    void Add(UnprojectedAscent ascent);

    void Remove(UnprojectedAscent ascent);
}
