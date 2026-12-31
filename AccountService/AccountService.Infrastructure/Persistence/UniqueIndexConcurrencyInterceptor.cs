using Common.Application.Exceptions;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MySql.Data.MySqlClient;

namespace AccountService.Infrastructure.Persistence;

public sealed class UniqueIndexConcurrencyInterceptor : SaveChangesInterceptor
{
    public const string ProfileSlugIndex = "ux_profiles_slug";

    public const string CollectionNameIndex = "ux_collections_profile_name";

    private static readonly string[] Indexes = [ProfileSlugIndex, CollectionNameIndex];

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        TranslateUniqueClash(eventData);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        TranslateUniqueClash(eventData);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private static void TranslateUniqueClash(DbContextErrorEventData eventData)
    {
        if (eventData.Exception.InnerException is MySqlException { Number: (int)MySqlErrorCode.DuplicateKeyEntry } clash
            && Array.Exists(Indexes, index => clash.Message.EndsWith($"{index}'", StringComparison.Ordinal)))
        {
            throw new ConcurrencyConflictException(eventData.Exception);
        }
    }
}
