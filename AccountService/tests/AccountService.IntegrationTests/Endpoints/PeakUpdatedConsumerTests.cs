using System.Net.Http.Json;
using AccountService.Application.Collections.GetCollectionById;
using AccountService.Domain.Profiles;
using AccountService.IntegrationTests.TestData;
using Common.Contracts.Peaks;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.Endpoints;

[Collection(nameof(AccountServiceCollection))]
public sealed class PeakUpdatedConsumerTests(AccountServiceApiFactory factory)
{
    private readonly AccountServiceApiFactory _factory = factory;

    [Fact]
    public async Task Consume_PeakUpdatedWithACorrectedAltitude_RefreshesTheHighestAltitudeOfTheProfile()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        Guid peakId = Guid.CreateVersion7();
        await _factory.PublishAsync(
            AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 14025, peakName: "Pyramid Peak"));
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.HighestAltitudeMeters == 14025);

        await _factory.PublishAsync(AscentEvents.PeakUpdated(peakId, "Pyramid Peak", 4275));

        ProfileStats? stats = await _factory.WaitForStatsAsync(
            userId, candidate => candidate.Overall.HighestAltitudeMeters == 4275);
        stats!.Overall.HighestAltitudeMeters.Should().Be(4275);
    }

    [Fact]
    public async Task Consume_PeakUpdatedWithACorrectedAltitude_RefreshesThePeakInEveryCollection()
    {
        using HttpClient client = await SeededClientAsync();
        using HttpResponseMessage created = await client.PostAsJsonAsync(
            "/api/collections", new { name = "Colorado", description = (string?)null });
        Guid collectionId = await created.Content.ReadFromJsonAsync<Guid>();
        Guid peakId = _factory.PeakCatalog.Register("Pyramid Peak", 14025);
        (await client.PostAsJsonAsync($"/api/collections/{collectionId}/peaks", new { peakId })).Dispose();

        PeakUpdated message = AscentEvents.PeakUpdated(peakId, "Pyramid Peak", 4275);
        await _factory.PublishAsync(message);
        await _factory.PublishAsync(message);

        int? altitude = await WaitForAltitudeAsync(client, collectionId, 4275);
        altitude.Should().Be(4275);
    }

    private static async Task<int?> WaitForAltitudeAsync(HttpClient client, Guid collectionId, int expected)
    {
        int? altitude = null;

        for (int attempt = 0; attempt < 40 && altitude != expected; attempt++)
        {
            CollectionDetailResponse? detail =
                await client.GetFromJsonAsync<CollectionDetailResponse>($"/api/collections/{collectionId}");
            altitude = detail!.Peaks.Items.Single().PeakAltitudeMeters;

            if (altitude != expected)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500));
            }
        }

        return altitude;
    }

    private async Task<HttpClient> SeededClientAsync()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());

        return _factory.CreateAuthenticatedClient(userId);
    }
}
