using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using Common.Application.Abstractions;

namespace AccountService.Application.ProfileAscents;

internal sealed class AscentProjection(
    IProfileAscentRepository ascentRepository,
    IUnprojectedAscentRepository unprojectedRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
{
    public async Task SaveAsync(
        Profile profile,
        IReadOnlyCollection<ProfileAscent> ascents,
        CancellationToken cancellationToken)
    {
        profile.RefreshStats(ProfileStatsCalculator.Calculate(ascents), dateTimeProvider.UtcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RememberAsync(
        Guid ascentId,
        Action<UnprojectedAscent> remember,
        CancellationToken cancellationToken)
    {
        UnprojectedAscent? known = await unprojectedRepository.GetAsync(ascentId, cancellationToken);

        if (known is null)
        {
            known = UnprojectedAscent.For(ascentId);
            unprojectedRepository.Add(known);
        }

        remember(known);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ReconcileAsync(Profile profile, Guid ascentId, CancellationToken cancellationToken)
    {
        UnprojectedAscent? known = await unprojectedRepository.GetAsync(ascentId, cancellationToken);

        if (known is null)
        {
            return;
        }

        IReadOnlyCollection<ProfileAscent> ascents =
            await ascentRepository.GetByProfileAsync(profile.Id, cancellationToken);

        ProfileAscent? record = ascents.FirstOrDefault(ascent => ascent.AscentId == ascentId);

        if (record is not null)
        {
            await SaveAsync(profile, Settle(record, known, ascents), cancellationToken);
        }
    }

    private IReadOnlyCollection<ProfileAscent> Settle(
        ProfileAscent record,
        UnprojectedAscent known,
        IReadOnlyCollection<ProfileAscent> ascents)
    {
        if (known.IsDeleted)
        {
            ascentRepository.Remove(record);

            return [.. ascents.Where(ascent => ascent.Id != record.Id)];
        }

        if (known.PendingChange is { } change)
        {
            record.Apply(change);
        }

        unprojectedRepository.Remove(known);

        return ascents;
    }
}
