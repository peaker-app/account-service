using System.Linq.Expressions;
using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.SearchProfiles;
using AccountService.Domain.Profiles;
using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;

namespace AccountService.Infrastructure.Persistence.Repositories;

internal sealed class ProfileSearchReader(AccountDbContext context) : IProfileSearchReader
{
    public async Task<PagedResult<ProfileCardRow>> SearchAsync(
        string term,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        ProfileSearchPatterns patterns = ProfileSearchPatterns.For(term);

        int totalCount = await context.Database
            .SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM profiles
                WHERE moderation_status = 'Visible'
                  AND (display_name LIKE {patterns.Prefix} OR display_name LIKE {patterns.WordPrefix}
                   OR slug LIKE {patterns.Prefix})
                """)
            .SingleAsync(cancellationToken);

        List<ProfileCardSqlRow> rows = await context.Database
            .SqlQuery<ProfileCardSqlRow>($"""
                SELECT user_id AS UserId, display_name AS DisplayName, slug AS Slug,
                       avatar_public_id AS AvatarPublicId, visibility AS Visibility
                FROM profiles
                WHERE moderation_status = 'Visible'
                  AND (display_name LIKE {patterns.Prefix} OR display_name LIKE {patterns.WordPrefix}
                   OR slug LIKE {patterns.Prefix})
                ORDER BY (slug = {patterns.Exact}) DESC, display_name, id
                LIMIT {page.Size} OFFSET {page.Skip}
                """)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProfileCardRow>([.. rows.Select(row => row.ToCardRow())], page.Page, page.Size, totalCount);
    }

    public async Task<IReadOnlyList<ProfileCardRow>> FindCardsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        return await context.Profiles
            .AsNoTracking()
            .Where(UserIdIn(userIds))
            .Where(profile => profile.ModerationStatus == ProfileModerationStatus.Visible)
            .Select(profile => new ProfileCardRow(
                profile.UserId,
                profile.DisplayName.Value,
                profile.Slug.Value,
                profile.Avatar == null ? null : profile.Avatar.PublicId,
                profile.Visibility))
            .ToListAsync(cancellationToken);
    }

    private static Expression<Func<Profile, bool>> UserIdIn(IReadOnlyCollection<Guid> userIds)
    {
        ParameterExpression profile = Expression.Parameter(typeof(Profile), "profile");
        MemberExpression userId = Expression.Property(profile, nameof(Profile.UserId));

        Expression body = userIds
            .Select(id => (Expression)Expression.Equal(userId, Expression.Constant(id)))
            .Aggregate(Expression.OrElse);

        return Expression.Lambda<Func<Profile, bool>>(body, profile);
    }

    private sealed record ProfileSearchPatterns(string Prefix, string WordPrefix, string Exact)
    {
        public static ProfileSearchPatterns For(string term)
        {
            string escaped = term.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);

            return new ProfileSearchPatterns($"{escaped}%", $"% {escaped}%", term);
        }
    }

    private sealed record ProfileCardSqlRow(
        Guid UserId,
        string DisplayName,
        string Slug,
        string? AvatarPublicId,
        string Visibility)
    {
        public ProfileCardRow ToCardRow() => new(
            UserId,
            DisplayName,
            Slug,
            AvatarPublicId,
            Enum.Parse<ProfileVisibility>(Visibility));
    }
}
