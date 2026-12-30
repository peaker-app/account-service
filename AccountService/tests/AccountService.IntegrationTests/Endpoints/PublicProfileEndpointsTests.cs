using System.Net;
using System.Net.Http.Json;
using AccountService.Application.Profiles.GetPublicProfile;
using AccountService.IntegrationTests.TestData;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.Endpoints;

[Collection(nameof(AccountServiceCollection))]
public sealed class PublicProfileEndpointsTests(AccountServiceApiFactory factory)
{
    private readonly AccountServiceApiFactory _factory = factory;

    [Fact]
    public async Task GetPublicProfile_PublicProfile_ReturnsToAnonymousWithStats()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        using HttpClient client = _factory.CreateClient();

        PublicProfileResponse? profile = await client.GetFromJsonAsync<PublicProfileResponse>(
            $"/api/profiles/{userId}");

        profile!.UserId.Should().Be(userId);
        profile.Stats!.TotalAscents.Should().Be(0);
    }

    [Fact]
    public async Task GetPublicProfile_WithPrivateAscents_ExcludesThemFromTheStats()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        Guid anetoId = Guid.CreateVersion7();

        await _factory.PublishAsync(AscentEvents.Registered(userId, Guid.CreateVersion7(), anetoId, 3404));
        await _factory.PublishAsync(AscentEvents.Registered(
            userId, Guid.CreateVersion7(), Guid.CreateVersion7(), 4808, AscentEvents.Private, "Mont Blanc"));
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 2);

        using HttpClient anonymous = _factory.CreateClient();
        PublicProfileResponse? profile = await anonymous.GetFromJsonAsync<PublicProfileResponse>(
            $"/api/profiles/{userId}");

        profile!.Stats.Should().BeEquivalentTo(new
        {
            TotalAscents = 1,
            DistinctPeaks = 1,
            HighestAltitudeMeters = 3404,
            HighestPeakId = anetoId,
            HighestPeakName = "Aneto"
        });
    }

    [Fact]
    public async Task GetPublicProfile_PrivateProfile_ReturnsOnlyTheCardToAnonymous()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        await MakePrivateAsync(userId);
        using HttpClient anonymous = _factory.CreateClient();

        PublicProfileResponse? profile = await anonymous.GetFromJsonAsync<PublicProfileResponse>(
            $"/api/profiles/{userId}");

        profile.Should().BeEquivalentTo(new
        {
            UserId = userId,
            DisplayName = "Rubén",
            Visibility = "Private",
            Bio = (string?)null,
            CountryCode = (string?)null,
            Stats = (object?)null
        });
    }

    [Fact]
    public async Task GetPublicProfileBySlug_PrivateProfile_ReturnsTheCardInsteadOf404()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        string username = ApiTestHelpers.UniqueUsername();
        await _factory.SeedProfileAsync(userId, username);
        await MakePrivateAsync(userId);
        using HttpClient anonymous = _factory.CreateClient();

        using HttpResponseMessage response = await anonymous.GetAsync($"/api/profiles/by-slug/{username}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetPublicProfile_PrivateProfile_ReturnsOnlyTheCardToANonFollower()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        await MakePrivateAsync(userId);
        using HttpClient stranger = _factory.CreateAuthenticatedClient(ApiTestHelpers.NewUserId());

        PublicProfileResponse? profile = await stranger.GetFromJsonAsync<PublicProfileResponse>(
            $"/api/profiles/{userId}");

        profile!.Stats.Should().BeNull();
    }

    [Fact]
    public async Task GetPublicProfile_PrivateProfile_ReturnsTheFullProfileToAFollower()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        Guid followerId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        await MakePrivateAsync(userId);
        _factory.RelationshipDirectory.Follow(followerId, userId);
        using HttpClient follower = _factory.CreateAuthenticatedClient(followerId);

        PublicProfileResponse? profile = await follower.GetFromJsonAsync<PublicProfileResponse>(
            $"/api/profiles/{userId}");

        profile!.Stats.Should().NotBeNull();
    }

    [Fact]
    public async Task GetPublicProfile_PrivateProfileWithTheDirectoryDown_FallsBackToTheCard()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        Guid followerId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        await MakePrivateAsync(userId);
        _factory.RelationshipDirectory.Follow(followerId, userId);
        _factory.RelationshipDirectory.MakeUnreachableFor(userId);
        using HttpClient follower = _factory.CreateAuthenticatedClient(followerId);

        PublicProfileResponse? profile = await follower.GetFromJsonAsync<PublicProfileResponse>(
            $"/api/profiles/{userId}");

        profile!.Stats.Should().BeNull();
    }

    [Fact]
    public async Task GetPublicProfileBySlug_TheBlockedOneGets404ButTheBlockerGetsTheBlockedCard()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        Guid blockedId = ApiTestHelpers.NewUserId();
        string username = ApiTestHelpers.UniqueUsername();
        await _factory.SeedProfileAsync(userId, username);
        _factory.RelationshipDirectory.Block(userId, blockedId);
        string slug = (await _factory.CreateClient().GetFromJsonAsync<PublicProfileResponse>($"/api/profiles/{userId}"))!.Slug;
        using HttpClient blocked = _factory.CreateAuthenticatedClient(blockedId);

        using HttpResponseMessage asBlocked = await blocked.GetAsync($"/api/profiles/by-slug/{slug}");
        using HttpResponseMessage asAnonymous = await _factory.CreateClient().GetAsync($"/api/profiles/by-slug/{slug}");
        string blockedSlug = await SeedSlugAsync(blockedId);
        using HttpClient blocker = _factory.CreateAuthenticatedClient(userId);
        PublicProfileResponse? asBlocker =
            await blocker.GetFromJsonAsync<PublicProfileResponse>($"/api/profiles/by-slug/{blockedSlug}");

        asBlocked.StatusCode.Should().Be(HttpStatusCode.NotFound);
        asAnonymous.StatusCode.Should().Be(HttpStatusCode.OK);
        asBlocker!.BlockedByViewer.Should().BeTrue();
        asBlocker.Stats.Should().BeNull();
        asBlocker.Bio.Should().BeNull();
    }

    [Fact]
    public async Task GetPublicProfile_PrivateProfile_ReturnsToOwner()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        await MakePrivateAsync(userId);
        using HttpClient ownerClient = _factory.CreateAuthenticatedClient(userId);

        using HttpResponseMessage response = await ownerClient.GetAsync($"/api/profiles/{userId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetPublicProfile_UnknownUser_ReturnsNotFound()
    {
        using HttpClient client = _factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync($"/api/profiles/{ApiTestHelpers.NewUserId()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task MakePrivateAsync(Guid userId)
    {
        using HttpClient ownerClient = _factory.CreateAuthenticatedClient(userId);
        using HttpResponseMessage response = await ownerClient.PutJsonAsync(
            "/api/profiles/me",
            new { displayName = "Rubén", bio = (string?)null, countryCode = (string?)null, visibility = "Private" });

        response.EnsureSuccessStatusCode();
    }

    private async Task<string> SeedSlugAsync(Guid userId)
    {
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());

        return (await _factory.CreateClient().GetFromJsonAsync<PublicProfileResponse>($"/api/profiles/{userId}"))!.Slug;
    }
}
