using Common.Domain.Abstractions;

namespace AccountService.Domain.ProfileAscents;

public sealed class UnprojectedAscent : AggregateRoot
{
    private UnprojectedAscent()
    {
    }

    private UnprojectedAscent(Guid ascentId) : base(ascentId)
    {
    }

    public bool IsDeleted { get; private set; }

    public DateOnly? AscentDate { get; private set; }

    public AscentVisibility? Visibility { get; private set; }

    public bool IsModerationHidden { get; private set; }

    public DateTime LastEventAtUtc { get; private set; }

    public ProfileAscentChange? PendingChange =>
        AscentDate is { } ascentDate && Visibility is { } visibility
            ? new ProfileAscentChange(ascentDate, visibility, IsModerationHidden, LastEventAtUtc)
            : null;

    public static UnprojectedAscent For(Guid ascentId) => new(ascentId);

    public void Apply(ProfileAscentChange change)
    {
        if (IsDeleted || change.OccurredAtUtc < LastEventAtUtc)
        {
            return;
        }

        AscentDate = change.AscentDate;
        Visibility = change.Visibility;
        IsModerationHidden = change.IsModerationHidden;
        LastEventAtUtc = change.OccurredAtUtc;
    }

    public void MarkDeleted(DateTime occurredAtUtc)
    {
        IsDeleted = true;
        AscentDate = null;
        Visibility = null;
        IsModerationHidden = false;
        LastEventAtUtc = occurredAtUtc;
    }
}
