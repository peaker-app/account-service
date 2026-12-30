using System.Net;
using System.Net.Http.Json;
using AccountService.Application.Profiles.GetPublicProfile;
using AccountService.Application.Profiles.SearchProfiles;
using AccountService.Domain.Profiles;
using AccountService.IntegrationTests.TestData;
using Common.API.Responses;
using Common.Contracts.Ascents;
using Common.Contracts.Moderation;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.Endpoints;

[Collection(nameof(AccountServiceCollection))]
public sealed class ModerationConsumerTests(AccountServiceApiFactory factory)
{
    private static readonly DateOnly AscentDate = new(2025, 7, 14);

    [Fact]
    public async Task HidingAPublicAscent_DiscountsItsPeak_AndRestoringBringsItBack()
    {
        (Guid userId, _) = await ProfileAsync();
        Guid aneto = Guid.CreateVersion7();
        Guid montBlanc = Guid.CreateVersion7();
        Guid hiddenAscent = Guid.CreateVersion7();
        await factory.PublishAsync(AscentEvents.Registered(userId, Guid.CreateVersion7(), aneto, 3404));
        await factory.PublishAsync(AscentEvents.Registered(userId, hiddenAscent, montBlanc, 4808, peakName: "Mont Blanc"));
        await factory.WaitForStatsAsync(userId, stats => stats.Public.DistinctPeaks == 2);

        await factory.PublishAsync(AscentEvents.Updated(userId, hiddenAscent, montBlanc, AscentDate, moderationStatus: "Hidden"));
        ProfileStats? hidden = await factory.WaitForStatsAsync(userId, stats => stats.Public.DistinctPeaks == 1);
        await factory.PublishAsync(AscentEvents.Updated(userId, hiddenAscent, montBlanc, AscentDate));
        ProfileStats? restored = await factory.WaitForStatsAsync(userId, stats => stats.Public.DistinctPeaks == 2);

        hidden!.Public.Should().BeEquivalentTo(new { DistinctPeaks = 1, HighestPeakId = (Guid?)aneto });
        hidden.Overall.DistinctPeaks.Should().Be(2);
        restored!.Public.HighestPeakId.Should().Be(montBlanc);
    }

    [Fact]
    public async Task AReplayedHiddenAscent_DoesNotCountAsPublic()
    {
        (Guid userId, _) = await ProfileAsync();
        AscentRegistered replayed = AscentEvents.Registered(userId, Guid.CreateVersion7(), Guid.CreateVersion7(), 3404)
            with { ModerationStatus = "Hidden" };

        await factory.PublishAsync(replayed);
        ProfileStats? stats = await factory.WaitForStatsAsync(userId, current => current.Overall.TotalAscents == 1);

        stats!.Public.TotalAscents.Should().Be(0);
    }

    [Fact]
    public async Task HidingAProfile_MakesItNotFoundForOthersAndOutOfSearchAndCards()
    {
        (Guid userId, string username) = await ProfileAsync();
        int announcedBefore = await factory.CountProfileUpdatedOutboxMessagesAsync(userId);

        await factory.PublishAsync(Hidden(userId, userId));
        await WaitForStatusAsync(userId, HttpStatusCode.NotFound);
        using HttpClient anonymous = factory.CreateClient();
        using HttpClient owner = factory.CreateAuthenticatedClient(userId);
        PublicProfileResponse mine = (await owner.GetFromJsonAsync<PublicProfileResponse>($"/api/profiles/{userId}"))!;
        PagedResponse<ProfileCardResponse> search = (await anonymous.GetFromJsonAsync<PagedResponse<ProfileCardResponse>>(
            $"/api/profiles/search?q={username}&size=100"))!;
        List<ProfileCardResponse> cards = (await anonymous.GetFromJsonAsync<List<ProfileCardResponse>>(
            $"/api/profiles/cards?ids={userId}"))!;

        (await anonymous.GetAsync($"/api/profiles/by-slug/{username}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        mine.ModerationStatus.Should().Be("Hidden");
        search.Items.Should().NotContain(card => card.UserId == userId);
        cards.Should().BeEmpty();
        (await factory.CountProfileUpdatedOutboxMessagesAsync(userId)).Should().BeGreaterThan(announcedBefore);
    }

    [Fact]
    public async Task RestoringAProfile_MakesItVisibleAgain()
    {
        (Guid userId, _) = await ProfileAsync();
        await factory.PublishAsync(Hidden(userId, userId));
        await WaitForStatusAsync(userId, HttpStatusCode.NotFound);

        await factory.PublishAsync(Restored(userId));

        (await WaitForStatusAsync(userId, HttpStatusCode.OK)).Should().BeTrue();
    }

    [Fact]
    public async Task AProfileModerationWithAMismatchedOwner_IsIgnored()
    {
        (Guid userId, _) = await ProfileAsync();

        await factory.PublishAsync(Hidden(userId, Guid.CreateVersion7()));
        await Task.Delay(TimeSpan.FromSeconds(2));
        using HttpClient anonymous = factory.CreateClient();

        (await anonymous.GetAsync($"/api/profiles/{userId}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static ContentHidden Hidden(Guid targetId, Guid ownerId) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        TargetType = "Profile",
        TargetId = targetId,
        OwnerUserId = ownerId,
        ActionId = Guid.CreateVersion7()
    };

    private static ContentRestored Restored(Guid userId) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        TargetType = "Profile",
        TargetId = userId,
        OwnerUserId = userId,
        ActionId = Guid.CreateVersion7()
    };

    private async Task<bool> WaitForStatusAsync(Guid userId, HttpStatusCode expected)
    {
        using HttpClient anonymous = factory.CreateClient();

        for (int attempt = 0; attempt < 20; attempt++)
        {
            using HttpResponseMessage response = await anonymous.GetAsync($"/api/profiles/{userId}");

            if (response.StatusCode == expected)
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }

        return false;
    }

    private async Task<(Guid UserId, string Username)> ProfileAsync()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        string username = ApiTestHelpers.UniqueUsername();
        await factory.SeedProfileAsync(userId, username);

        return (userId, username);
    }
}
