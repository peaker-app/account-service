using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using AccountService.Application.Abstractions;
using AccountService.Domain.Profiles;
using Common.Domain.Results;
using Microsoft.Extensions.Logging;
using Polly;

namespace AccountService.Infrastructure.ExternalServices;

internal sealed class SocialRelationshipHttpClient(
    HttpClient httpClient,
    ILogger<SocialRelationshipHttpClient> logger) : IRelationshipDirectory
{
    private static readonly Uri BatchRoute = new("internal/relationships/batch", UriKind.Relative);

    public async Task<Result<ProfileRelationship>> GetAsync(Guid viewerId, Guid ownerId, CancellationToken cancellationToken)
    {
        Uri route = new(
            string.Create(CultureInfo.InvariantCulture, $"internal/relationships/{viewerId}/{ownerId}"),
            UriKind.Relative);

        try
        {
            RelationshipResource? relationship =
                await httpClient.GetFromJsonAsync<RelationshipResource>(route, cancellationToken);

            return relationship is null
                ? Result.Failure<ProfileRelationship>(ProfileErrors.RelationshipDirectoryUnavailable)
                : new ProfileRelationship(relationship.Follows, relationship.Blocked, relationship.BlockedByViewer);
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            logger.LogWarning(exception, "The relationship directory could not resolve {OwnerId}", ownerId);

            return Result.Failure<ProfileRelationship>(ProfileErrors.RelationshipDirectoryUnavailable);
        }
    }

    public async Task<Result<IReadOnlySet<Guid>>> FindBlockedAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await httpClient.PostAsJsonAsync(
                BatchRoute, new RelationshipBatchResource(viewerId, ownerIds), cancellationToken);
            response.EnsureSuccessStatusCode();
            RelationshipResource[]? relationships =
                await response.Content.ReadFromJsonAsync<RelationshipResource[]>(cancellationToken);

            return relationships is null
                ? Result.Failure<IReadOnlySet<Guid>>(ProfileErrors.RelationshipDirectoryUnavailable)
                : relationships.Where(relationship => relationship.Blocked).Select(relationship => relationship.OwnerId).ToHashSet();
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            logger.LogWarning(exception, "The relationship directory could not resolve a batch of {Count} owners", ownerIds.Count);

            return Result.Failure<IReadOnlySet<Guid>>(ProfileErrors.RelationshipDirectoryUnavailable);
        }
    }

    private static bool IsUnavailable(Exception exception) =>
        exception is HttpRequestException or TaskCanceledException or ExecutionRejectedException or JsonException;
}
