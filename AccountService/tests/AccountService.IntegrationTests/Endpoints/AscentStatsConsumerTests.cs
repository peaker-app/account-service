using AccountService.Domain.Profiles;
using AccountService.IntegrationTests.TestData;
using Common.Contracts.Ascents;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.Endpoints;

[Collection(nameof(AccountServiceCollection))]
public sealed class AscentStatsConsumerTests(AccountServiceApiFactory factory)
{
    private readonly AccountServiceApiFactory _factory = factory;

    [Fact]
    public async Task Consume_AscentRegistered_ProjectsTheAscentAndRefreshesTheStats()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();

        await _factory.PublishAsync(
            AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 3404));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);
        stats!.Overall.Should().BeEquivalentTo(new
        {
            TotalAscents = 1,
            DistinctPeaks = 1,
            HighestAltitudeMeters = 3404,
            HighestPeakId = peakId,
            LastAscentDate = new DateOnly(2025, 7, 14)
        });
    }

    [Fact]
    public async Task Consume_SameAscentRegisteredTwice_DoesNotAlterTheCounters()
    {
        Guid userId = await SeededProfileAsync();
        AscentRegistered message = AscentEvents.Registered(
            userId, Guid.CreateVersion7(), Guid.CreateVersion7(), 3404);

        await _factory.PublishAsync(message);
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);
        await _factory.PublishAsync(message);
        await Task.Delay(TimeSpan.FromSeconds(2));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, _ => true);
        stats!.Overall.TotalAscents.Should().Be(1);
        (await _factory.CountProjectedAscentsAsync(message.AscentId)).Should().Be(1);
    }

    [Fact]
    public async Task Consume_AscentRegisteredForTheSamePeakTwice_CountsOneDistinctPeak()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();

        await _factory.PublishAsync(AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 3404));
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);
        await _factory.PublishAsync(AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 3404));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 2);
        stats!.Overall.DistinctPeaks.Should().Be(1);
    }

    [Fact]
    public async Task Consume_AscentDeleted_RecalculatesWithoutTheDeletedAscent()
    {
        Guid userId = await SeededProfileAsync();
        Guid anetoId = Guid.CreateVersion7();
        Guid montBlancId = Guid.CreateVersion7();
        Guid highestAscentId = Guid.CreateVersion7();

        await _factory.PublishAsync(AscentEvents.Registered(userId, Guid.CreateVersion7(), anetoId, 3404));
        await _factory.PublishAsync(
            AscentEvents.Registered(userId, highestAscentId, montBlancId, 4808, peakName: "Mont Blanc"));
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 2);

        await _factory.PublishAsync(AscentEvents.Deleted(userId, highestAscentId, montBlancId));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);
        stats!.Overall.Should().BeEquivalentTo(new
        {
            TotalAscents = 1,
            DistinctPeaks = 1,
            HighestAltitudeMeters = 3404,
            HighestPeakId = anetoId
        });
    }

    [Fact]
    public async Task Consume_AscentUpdated_MovesTheLastAscentDate()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();
        Guid ascentId = Guid.CreateVersion7();
        DateOnly newDate = new(2026, 6, 1);

        await _factory.PublishAsync(AscentEvents.Registered(userId, ascentId, peakId, 3404));
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);

        await _factory.PublishAsync(AscentEvents.Updated(userId, ascentId, peakId, newDate));

        ProfileStats? stats = await _factory.WaitForStatsAsync(
            userId, stats => stats.Overall.LastAscentDate == newDate);
        stats!.Overall.LastAscentDate.Should().Be(newDate);
    }

    [Fact]
    public async Task Consume_AscentUpdatedToPrivate_DropsItFromThePublicBlock()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();
        Guid ascentId = Guid.CreateVersion7();

        await _factory.PublishAsync(AscentEvents.Registered(userId, ascentId, peakId, 3404));
        await _factory.WaitForStatsAsync(userId, stats => stats.Public.TotalAscents == 1);

        await _factory.PublishAsync(AscentEvents.Updated(
            userId, ascentId, peakId, new DateOnly(2025, 7, 14), AscentEvents.Private));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, stats => stats.Public.TotalAscents == 0);
        stats!.Public.Should().Be(ProfileStatsSnapshot.Empty);
        stats.Overall.TotalAscents.Should().Be(1);
    }

    [Fact]
    public async Task Consume_AscentUpdatedToFollowersOnly_DropsItsPeakFromThePublicBlock()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();
        Guid ascentId = Guid.CreateVersion7();

        await _factory.PublishAsync(AscentEvents.Registered(userId, ascentId, peakId, 3404));
        await _factory.WaitForStatsAsync(userId, stats => stats.Public.DistinctPeaks == 1);

        await _factory.PublishAsync(AscentEvents.Updated(
            userId, ascentId, peakId, new DateOnly(2025, 7, 14), AscentEvents.FollowersOnly));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, stats => stats.Public.DistinctPeaks == 0);
        stats!.Public.Should().Be(ProfileStatsSnapshot.Empty);
        stats.Overall.DistinctPeaks.Should().Be(1);
    }

    [Fact]
    public async Task Consume_AscentRegisteredAsFollowersOnly_CountsOnlyInTheOverallBlock()
    {
        Guid userId = await SeededProfileAsync();

        await _factory.PublishAsync(AscentEvents.Registered(
            userId, Guid.CreateVersion7(), Guid.CreateVersion7(), 3404, AscentEvents.FollowersOnly));

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);
        stats!.Public.Should().Be(ProfileStatsSnapshot.Empty);
    }

    [Fact]
    public async Task Consume_AscentDeletedBeforeItsRegistration_LeavesNoAscentBehind()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();
        AscentRegistered late = AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 3404);
        AscentDeleted deletion = AscentEvents.Deleted(userId, late.AscentId, peakId);

        await _factory.PublishAsync(deletion);
        await _factory.WaitForConsumptionAsync(deletion.MessageId);
        await _factory.PublishAsync(late);
        await _factory.WaitForConsumptionAsync(late.MessageId);

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, _ => true);
        stats!.Overall.Should().Be(ProfileStatsSnapshot.Empty);
        (await _factory.CountProjectedAscentsAsync(late.AscentId)).Should().Be(0);
    }

    [Fact]
    public async Task Consume_AscentTurnedPrivateBeforeItsRegistration_NeverCountsAsPublic()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();
        AscentRegistered late = AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 3404);
        AscentUpdated edit = AscentEvents.Updated(
            userId, late.AscentId, peakId, new DateOnly(2025, 7, 14), AscentEvents.Private);

        await _factory.PublishAsync(edit);
        await _factory.WaitForConsumptionAsync(edit.MessageId);
        await _factory.PublishAsync(late);
        await _factory.WaitForConsumptionAsync(late.MessageId);

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, _ => true);
        stats!.Overall.TotalAscents.Should().Be(1);
        stats.Public.Should().Be(ProfileStatsSnapshot.Empty);
    }

    [Fact]
    public async Task Consume_AnEditOlderThanTheLastOne_IsIgnored()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();
        Guid ascentId = Guid.CreateVersion7();
        DateOnly date = new(2025, 7, 14);
        AscentRegistered registration = AscentEvents.Registered(userId, ascentId, peakId, 3404);
        AscentUpdated stale = AscentEvents.Updated(userId, ascentId, peakId, date);
        AscentUpdated latest = AscentEvents.Updated(userId, ascentId, peakId, date, AscentEvents.Private);

        foreach (AscentUpdated edit in new[] { latest, stale })
        {
            await _factory.PublishAsync(registration);
            await _factory.WaitForConsumptionAsync(registration.MessageId);
            await _factory.PublishAsync(edit);
            await _factory.WaitForConsumptionAsync(edit.MessageId);
        }

        ProfileStats? stats = await _factory.WaitForStatsAsync(userId, _ => true);
        stats!.Public.Should().Be(ProfileStatsSnapshot.Empty);
    }

    [Fact]
    public async Task Consume_PeakRenamed_RefreshesTheHighestPeakName()
    {
        Guid userId = await SeededProfileAsync();
        Guid peakId = Guid.CreateVersion7();

        await _factory.PublishAsync(AscentEvents.Registered(userId, Guid.CreateVersion7(), peakId, 3404));
        await _factory.WaitForStatsAsync(userId, stats => stats.Overall.TotalAscents == 1);

        await _factory.PublishAsync(AscentEvents.Renamed(peakId, "Pico de Aneto", 3410));

        ProfileStats? stats = await _factory.WaitForStatsAsync(
            userId, stats => stats.Overall.HighestPeakName == "Pico de Aneto");
        stats!.Overall.Should().BeEquivalentTo(new
        {
            HighestPeakName = "Pico de Aneto",
            HighestAltitudeMeters = 3410
        });
    }

    private async Task<Guid> SeededProfileAsync()
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await _factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());

        return userId;
    }
}
