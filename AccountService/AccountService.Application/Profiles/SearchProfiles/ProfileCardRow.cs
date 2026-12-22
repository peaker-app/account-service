using AccountService.Domain.Profiles;

namespace AccountService.Application.Profiles.SearchProfiles;

public sealed record ProfileCardRow(
    Guid UserId,
    string DisplayName,
    string Slug,
    string? AvatarPublicId,
    ProfileVisibility Visibility);
