using System.Net;
using System.Net.Http.Json;
using AccountService.Application.Profiles.ReplayProfiles;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.Endpoints;

[Collection(nameof(AccountServiceCollection))]
public sealed class ProfilePublicationTests(AccountServiceApiFactory factory)
{
    private readonly AccountServiceApiFactory _factory = factory;

    [Fact]
    public async Task CreateProfile_PublishesProfileUpdatedThroughTheOutbox()
    {
        Guid userId = ApiTestHelpers.NewUserId();

        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());

        int published = await _factory.CountProfileUpdatedOutboxMessagesAsync(userId);
        published.Should().Be(1);
    }

    [Fact]
    public async Task Replay_AsAdmin_RepublishesEveryProfile()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        using HttpClient admin = _factory.CreateAdminClient(ApiTestHelpers.NewUserId());

        using HttpResponseMessage response = await admin.PostAsync("/api/admin/profiles/replay", null);
        response.EnsureSuccessStatusCode();

        int published = await _factory.CountProfileUpdatedOutboxMessagesAsync(userId);
        published.Should().Be(2);
    }

    [Fact]
    public async Task UpdateProfile_PublishesTheCountry()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        using HttpClient client = _factory.CreateAuthenticatedClient(userId);

        using HttpResponseMessage response = await client.PutJsonAsync(
            "/api/profiles/me",
            new { displayName = "Rubén", bio = (string?)null, countryCode = "ES", visibility = "Public" });
        response.EnsureSuccessStatusCode();

        string? content = await _factory.LatestProfileUpdatedOutboxContentAsync(userId);
        content.Should().MatchRegex("(?i)\"countryCode\"\\s*:\\s*\"ES\"");
    }

    [Fact]
    public async Task Replay_AsAdmin_Returns202WithTheNumberOfProfiles()
    {
        await _factory.SeedProfileAsync(ApiTestHelpers.NewUserId(), ApiTestHelpers.UniqueUsername());
        using HttpClient admin = _factory.CreateAdminClient(ApiTestHelpers.NewUserId());

        using HttpResponseMessage response = await admin.PostAsync("/api/admin/profiles/replay", null);
        ProfileReplayResponse? replay = await response.Content.ReadFromJsonAsync<ProfileReplayResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        replay!.ProfilesRepublished.Should().BePositive();
    }

    [Fact]
    public async Task Replay_WithoutTheAdminRole_Returns403()
    {
        using HttpClient hiker = _factory.CreateAuthenticatedClient(ApiTestHelpers.NewUserId());

        using HttpResponseMessage response = await hiker.PostAsync("/api/admin/profiles/replay", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
