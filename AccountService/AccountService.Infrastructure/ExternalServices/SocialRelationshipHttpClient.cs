using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using AccountService.Application.Abstractions;
using AccountService.Domain.Profiles;
using Common.Domain.Results;
using Microsoft.Extensions.Logging;

namespace AccountService.Infrastructure.ExternalServices;

internal sealed class SocialRelationshipHttpClient(
    HttpClient httpClient,
    ILogger<SocialRelationshipHttpClient> logger) : IRelationshipDirectory
{
    public async Task<Result<bool>> FollowsAsync(Guid viewerId, Guid ownerId, CancellationToken cancellationToken)
    {
        Uri route = new(
            string.Create(CultureInfo.InvariantCulture, $"internal/relationships/{viewerId}/{ownerId}"),
            UriKind.Relative);

        try
        {
            RelationshipResource? relationship =
                await httpClient.GetFromJsonAsync<RelationshipResource>(route, cancellationToken);

            return relationship is null ? Result.Failure<bool>(ProfileErrors.RelationshipDirectoryUnavailable) : Result.Success(relationship.Follows);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(exception, "The relationship directory could not resolve {OwnerId}", ownerId);

            return Result.Failure<bool>(ProfileErrors.RelationshipDirectoryUnavailable);
        }
    }
}
