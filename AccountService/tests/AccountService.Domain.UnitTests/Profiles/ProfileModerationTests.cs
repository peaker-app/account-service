using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using AccountService.Domain.Profiles.Events;
using AccountService.Domain.UnitTests.TestData;
using FluentAssertions;
using Xunit;

namespace AccountService.Domain.UnitTests.Profiles;

public sealed class ProfileModerationTests
{
    [Fact]
    public void Hide_MakesTheProfileHiddenFromEveryoneButItsOwner()
    {
        Profile profile = Fresh();

        profile.Hide();

        profile.IsHidden.Should().BeTrue();
        profile.IsHiddenFrom(null).Should().BeTrue();
        profile.IsHiddenFrom(Guid.CreateVersion7()).Should().BeTrue();
        profile.IsHiddenFrom(profile.UserId).Should().BeFalse();
    }

    [Fact]
    public void Hide_AnnouncesTheProfileOnceSoTheCachesAreEvicted()
    {
        Profile profile = Fresh();

        profile.Hide();
        profile.Hide();

        profile.DomainEvents.OfType<ProfileUpdatedDomainEvent>().Should().ContainSingle();
    }

    [Fact]
    public void Restore_MakesTheProfileVisibleAgain()
    {
        Profile profile = Fresh();
        profile.Hide();
        profile.ClearDomainEvents();

        profile.Restore();

        profile.IsHidden.Should().BeFalse();
        profile.DomainEvents.OfType<ProfileUpdatedDomainEvent>().Should().ContainSingle();
    }

    [Fact]
    public void AModeratedPublicAscent_StopsCountingAsPublic()
    {
        ProfileAscent hidden = ProfileAscentMother.Create(ProfileAscentMother.MontBlanc);
        ProfileAscent visible = ProfileAscentMother.Create(ProfileAscentMother.Aneto);

        hidden.Apply(ModerationOf(hidden, isHidden: true));
        ProfileStatsUpdate stats = ProfileStatsCalculator.Calculate([hidden, visible]);

        hidden.IsPublic.Should().BeFalse();
        stats.Public.DistinctPeaks.Should().Be(1);
        stats.Public.HighestPeakId.Should().Be(ProfileAscentMother.AnetoId);
        stats.Overall.DistinctPeaks.Should().Be(2);
    }

    [Fact]
    public void AModeratedAscent_CountsAgainWhenRestored()
    {
        ProfileAscent ascent = ProfileAscentMother.Create();
        ascent.Apply(ModerationOf(ascent, isHidden: true));

        ascent.Apply(ModerationOf(ascent, isHidden: false));

        ascent.IsPublic.Should().BeTrue();
    }

    private static ProfileAscentChange ModerationOf(ProfileAscent ascent, bool isHidden) =>
        new(ascent.AscentDate, ascent.Visibility, isHidden, new DateTime(2026, 7, 23, 10, 0, 0, DateTimeKind.Utc));

    private static Profile Fresh()
    {
        Profile profile = ProfileMother.Create();
        profile.ClearDomainEvents();

        return profile;
    }
}
