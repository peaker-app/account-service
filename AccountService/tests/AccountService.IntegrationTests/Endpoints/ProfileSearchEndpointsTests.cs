using System.Net;
using System.Net.Http.Json;
using AccountService.Application.Profiles.SearchProfiles;
using Common.API.Responses;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.Endpoints;

[Collection(nameof(AccountServiceCollection))]
public sealed class ProfileSearchEndpointsTests(AccountServiceApiFactory factory)
{
    private readonly AccountServiceApiFactory _factory = factory;

    [Fact]
    public async Task Search_IgnoresCaseAndAccents()
    {
        string tag = UniqueTag();
        Guid userId = await SeedNamedProfileAsync($"Ánxela {tag}", "Public");
        using HttpClient anonymous = _factory.CreateClient();

        PagedResponse<ProfileCardResponse>? page = await SearchAsync(anonymous, $"ANXELA {tag.ToUpperInvariant()}");

        page!.Items.Select(card => card.UserId).Should().Contain(userId);
    }

    [Fact]
    public async Task Search_MatchesTheStartOfALaterWordOfTheDisplayName()
    {
        string tag = UniqueTag();
        Guid userId = await SeedNamedProfileAsync($"Montañera {tag}", "Public");
        using HttpClient anonymous = _factory.CreateClient();

        PagedResponse<ProfileCardResponse>? page = await SearchAsync(anonymous, tag);

        page!.Items.Select(card => card.UserId).Should().Contain(userId);
    }

    [Fact]
    public async Task Search_ReturnsAClosedProfileAsACardMarkedPrivate()
    {
        string tag = UniqueTag();
        Guid userId = await SeedNamedProfileAsync($"Cerrada {tag}", "Private");
        using HttpClient anonymous = _factory.CreateClient();

        PagedResponse<ProfileCardResponse>? page = await SearchAsync(anonymous, $"cerrada {tag}");

        page!.Items.Should().ContainSingle(card => card.UserId == userId).Which.Visibility.Should().Be("Private");
    }

    [Fact]
    public async Task Search_WithASession_LeavesOutWhoeverIsBlockedWithTheRequester()
    {
        string tag = UniqueTag();
        Guid blocked = await SeedNamedProfileAsync($"Bloqueada {tag}", "Public");
        Guid visible = await SeedNamedProfileAsync($"Visible {tag}", "Public");
        Guid requester = ApiTestHelpers.NewUserId();
        _factory.RelationshipDirectory.Block(requester, blocked);
        using HttpClient client = _factory.CreateAuthenticatedClient(requester);

        PagedResponse<ProfileCardResponse>? withSession = await SearchAsync(client, tag);
        PagedResponse<ProfileCardResponse>? anonymous = await SearchAsync(_factory.CreateClient(), tag);

        withSession!.Items.Select(card => card.UserId).Should().Equal(visible);
        anonymous!.Items.Select(card => card.UserId).Should().BeEquivalentTo([blocked, visible]);
    }

    [Fact]
    public async Task Search_WithoutMatches_ReturnsAnEmptyPage()
    {
        using HttpClient anonymous = _factory.CreateClient();

        PagedResponse<ProfileCardResponse>? page = await SearchAsync(anonymous, $"nadie{UniqueTag()}");

        page!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_WithATermShorterThanTwoCharacters_Returns400()
    {
        using HttpClient anonymous = _factory.CreateClient();

        using HttpResponseMessage response = await anonymous.GetAsync("/api/profiles/search?q=a");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_TreatsLikeWildcardsAsLiterals()
    {
        string tag = UniqueTag();
        await SeedNamedProfileAsync($"Comodín {tag}", "Public");
        using HttpClient anonymous = _factory.CreateClient();

        PagedResponse<ProfileCardResponse>? page = await SearchAsync(anonymous, "%%");

        page!.Items.Should().NotContain(card => card.DisplayName.Contains(tag, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cards_ReturnsTheExistingProfilesAndOmitsTheUnknownOnes()
    {
        Guid known = await SeedNamedProfileAsync($"Tarjeta {UniqueTag()}", "Private");
        using HttpClient anonymous = _factory.CreateClient();

        IReadOnlyList<ProfileCardResponse>? cards = await anonymous.GetFromJsonAsync<IReadOnlyList<ProfileCardResponse>>(
            $"/api/profiles/cards?ids={known}&ids={Guid.CreateVersion7()}");

        cards!.Should().ContainSingle().Which.UserId.Should().Be(known);
    }

    [Fact]
    public async Task Cards_WithMoreThanAHundredIds_Returns400()
    {
        using HttpClient anonymous = _factory.CreateClient();
        string ids = string.Join('&', Enumerable.Range(0, 101).Select(_ => $"ids={Guid.CreateVersion7()}"));

        using HttpResponseMessage response = await anonymous.GetAsync($"/api/profiles/cards?{ids}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static string UniqueTag() => $"t{Guid.CreateVersion7():N}"[..12];

    private static Task<PagedResponse<ProfileCardResponse>?> SearchAsync(HttpClient client, string term) =>
        client.GetFromJsonAsync<PagedResponse<ProfileCardResponse>>(
            $"/api/profiles/search?q={Uri.EscapeDataString(term)}&size=100");

    private async Task<Guid> SeedNamedProfileAsync(string displayName, string visibility)
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());
        using HttpClient owner = _factory.CreateAuthenticatedClient(userId);
        using HttpResponseMessage response = await owner.PutJsonAsync(
            "/api/profiles/me",
            new { displayName, bio = (string?)null, countryCode = (string?)null, visibility });
        response.EnsureSuccessStatusCode();

        return userId;
    }
}
