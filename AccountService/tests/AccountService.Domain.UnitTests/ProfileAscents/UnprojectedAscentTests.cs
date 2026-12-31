using AccountService.Domain.ProfileAscents;
using FluentAssertions;
using Xunit;

namespace AccountService.Domain.UnitTests.ProfileAscents;

public sealed class UnprojectedAscentTests
{
    private static readonly DateTime Now = new(2026, 7, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly ProfileAscentChange Change =
        new(new DateOnly(2026, 3, 1), AscentVisibility.Private, true, Now);

    [Fact]
    public void For_WithoutChanges_HasNothingPending() =>
        UnprojectedAscent.For(Guid.CreateVersion7()).PendingChange.Should().BeNull();

    [Fact]
    public void Apply_WithAChange_KeepsItPending()
    {
        UnprojectedAscent ascent = UnprojectedAscent.For(Guid.CreateVersion7());

        ascent.Apply(Change);

        ascent.PendingChange.Should().Be(Change);
    }

    [Fact]
    public void Apply_WithAnOlderChange_KeepsTheNewest()
    {
        UnprojectedAscent ascent = UnprojectedAscent.For(Guid.CreateVersion7());
        ascent.Apply(Change);

        ascent.Apply(Change with { Visibility = AscentVisibility.Public, OccurredAtUtc = Now.AddMinutes(-1) });

        ascent.PendingChange.Should().Be(Change);
    }

    [Fact]
    public void MarkDeleted_WithAPendingChange_ForgetsItsData()
    {
        UnprojectedAscent ascent = UnprojectedAscent.For(Guid.CreateVersion7());
        ascent.Apply(Change);

        ascent.MarkDeleted(Now.AddMinutes(1));

        ascent.Should().BeEquivalentTo(new
        {
            IsDeleted = true,
            AscentDate = (DateOnly?)null,
            Visibility = (AscentVisibility?)null
        });
    }

    [Fact]
    public void Apply_AfterTheDeletion_IsIgnored()
    {
        UnprojectedAscent ascent = UnprojectedAscent.For(Guid.CreateVersion7());
        ascent.MarkDeleted(Now);

        ascent.Apply(Change with { OccurredAtUtc = Now.AddMinutes(1) });

        ascent.PendingChange.Should().BeNull();
    }
}
