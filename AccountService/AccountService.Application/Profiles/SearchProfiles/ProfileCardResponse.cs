namespace AccountService.Application.Profiles.SearchProfiles;

public sealed record ProfileCardResponse(
    Guid UserId,
    string DisplayName,
    string Slug,
    string? AvatarUrl,
    string Visibility);
