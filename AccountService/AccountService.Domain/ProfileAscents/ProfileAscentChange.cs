namespace AccountService.Domain.ProfileAscents;

public sealed record ProfileAscentChange(
    DateOnly AscentDate,
    AscentVisibility Visibility,
    bool IsModerationHidden,
    DateTime OccurredAtUtc);
