using AccountService.Domain.ProfileAscents;
using AccountService.Domain.UnitTests.TestData;
using Common.Domain.Results;
using FluentAssertions;
using Xunit;

namespace AccountService.Domain.UnitTests.ProfileAscents;

public sealed class ProfileAscentTests
{
    private static readonly DateTime Now = new(2026, 7, 23, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithValidDraft_ReturnsProfileAscent()
    {
        Result<ProfileAscent> result = ProfileAscent.Create(ProfileAscentMother.Draft());

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithoutProfile_ReturnsProfileRequired()
    {
        ProfileAscentDraft draft = ProfileAscentMother.Draft() with { ProfileId = Guid.Empty };

        Result<ProfileAscent> result = ProfileAscent.Create(draft);

        result.Error.Should().Be(ProfileAscentErrors.ProfileRequired);
    }

    [Fact]
    public void Create_WithoutAscent_ReturnsAscentRequired()
    {
        ProfileAscentDraft draft = ProfileAscentMother.Draft() with { AscentId = Guid.Empty };

        Result<ProfileAscent> result = ProfileAscent.Create(draft);

        result.Error.Should().Be(ProfileAscentErrors.AscentRequired);
    }

    [Fact]
    public void Create_WithPrivateVisibility_IsNotPublic()
    {
        ProfileAscent ascent = ProfileAscentMother.Create(visibility: AscentVisibility.Private);

        ascent.IsPublic.Should().BeFalse();
    }

    [Fact]
    public void Create_WithFollowersOnlyVisibility_IsNotPublic()
    {
        ProfileAscent ascent = ProfileAscentMother.Create(visibility: AscentVisibility.FollowersOnly);

        ascent.IsPublic.Should().BeFalse();
    }

    [Fact]
    public void Apply_WithNewDateAndVisibility_ReplacesBoth()
    {
        ProfileAscent ascent = ProfileAscentMother.Create();
        DateOnly newDate = new(2026, 3, 1);

        ascent.Apply(new ProfileAscentChange(newDate, AscentVisibility.Private, false, Now));

        ascent.Should().BeEquivalentTo(new { AscentDate = newDate, Visibility = AscentVisibility.Private });
    }

    [Fact]
    public void Apply_WithAChangeOlderThanTheLastOne_KeepsTheNewest()
    {
        ProfileAscent ascent = ProfileAscentMother.Create();
        ascent.Apply(new ProfileAscentChange(new DateOnly(2026, 3, 1), AscentVisibility.Private, false, Now));

        ascent.Apply(new ProfileAscentChange(
            new DateOnly(2026, 2, 1), AscentVisibility.Public, false, Now.AddMinutes(-1)));

        ascent.Should().BeEquivalentTo(new
        {
            AscentDate = new DateOnly(2026, 3, 1),
            Visibility = AscentVisibility.Private
        });
    }

    [Fact]
    public void ApplyRegistration_OlderThanTheLastChange_KeepsThePeakToo()
    {
        ProfileAscent ascent = ProfileAscentMother.Create();
        PeakSnapshot current = ascent.Peak;
        ascent.Apply(new ProfileAscentChange(new DateOnly(2026, 3, 1), AscentVisibility.Private, false, Now));

        ascent.ApplyRegistration(
            ProfileAscentMother.Peak(ProfileAscentMother.AnetoId, "Obsoleto", 1),
            new ProfileAscentChange(new DateOnly(2026, 2, 1), AscentVisibility.Public, false, Now.AddMinutes(-1)));

        ascent.Should().BeEquivalentTo(new { Peak = current, Visibility = AscentVisibility.Private });
    }

    [Fact]
    public void SyncPeak_WithRenamedPeak_ReplacesTheDenormalisedSnapshot()
    {
        ProfileAscent ascent = ProfileAscentMother.Create();
        PeakSnapshot renamed = ProfileAscentMother.Peak(ProfileAscentMother.AnetoId, "Pico de Aneto", 3410);

        ascent.SyncPeak(renamed);

        ascent.Peak.Should().Be(renamed);
    }
}
