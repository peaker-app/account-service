using AccountService.Application.ProfileAscents;
using AccountService.Application.ProfileAscents.SyncAscent;
using AccountService.Application.UnitTests.TestData;
using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AccountService.Application.UnitTests.ProfileAscents;

public sealed class SyncAscentCommandHandlerTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateOnly NewDate = new(2026, 6, 1);

    private readonly IProfileRepository _profileRepository = Substitute.For<IProfileRepository>();
    private readonly IProfileAscentRepository _ascentRepository = Substitute.For<IProfileAscentRepository>();
    private readonly IUnprojectedAscentRepository _unprojectedRepository =
        Substitute.For<IUnprojectedAscentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly SyncAscentCommandHandler _handler;
    private readonly Profile _profile = ProfileFactory.For(UserId);
    private readonly ProfileAscent _record;

    public SyncAscentCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(ProfileFactory.Now);
        _profileRepository.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns(_profile);
        _record = ProfileAscentFactory.For(_profile.Id, ascentDate: new DateOnly(2024, 1, 5));
        _ascentRepository.GetByAscentIdAsync(_record.AscentId, Arg.Any<CancellationToken>()).Returns(_record);
        _ascentRepository.GetByProfileAsync(_profile.Id, Arg.Any<CancellationToken>()).Returns([_record]);
        _handler = new SyncAscentCommandHandler(
            _profileRepository,
            _ascentRepository,
            new AscentProjection(_ascentRepository, _unprojectedRepository, _unitOfWork, _dateTimeProvider));
    }

    [Fact]
    public async Task Handle_WithANewDate_MovesTheLastAscentDate()
    {
        Result result = await _handler.Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _profile.Stats.Overall.LastAscentDate.Should().Be(NewDate);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheAscentTurnsPrivate_DropsItFromThePublicBlock()
    {
        await _handler.Handle(Command(nameof(AscentVisibility.Private)), CancellationToken.None);

        _profile.Stats.Public.Should().Be(ProfileStatsSnapshot.Empty);
        _profile.Stats.Overall.TotalAscents.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenTheRecordIsMissing_RemembersTheEdit()
    {
        SyncAscentCommand command = Command(nameof(AscentVisibility.Private)) with { AscentId = Guid.CreateVersion7() };

        Result result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unprojectedRepository.Received(1).Add(Arg.Is<UnprojectedAscent>(known =>
            known!.Id == command.AscentId && known.Visibility == AscentVisibility.Private));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheRecordAppearsWhileRemembering_AppliesTheEditToIt()
    {
        UnprojectedAscent known = UnprojectedAscent.For(_record.AscentId);
        _unprojectedRepository.GetAsync(_record.AscentId, Arg.Any<CancellationToken>()).Returns(known);
        _ascentRepository.GetByAscentIdAsync(_record.AscentId, Arg.Any<CancellationToken>())
            .Returns((ProfileAscent?)null);

        await _handler.Handle(Command(), CancellationToken.None);

        _record.AscentDate.Should().Be(NewDate);
        _unprojectedRepository.Received(1).Remove(known);
    }

    [Fact]
    public async Task Handle_WithAnEventOlderThanTheLastOne_IgnoresIt()
    {
        await _handler.Handle(Command(nameof(AscentVisibility.Private)), CancellationToken.None);

        await _handler.Handle(
            Command() with { OccurredAtUtc = ProfileFactory.Now.AddMinutes(-1) }, CancellationToken.None);

        _record.Visibility.Should().Be(AscentVisibility.Private);
    }

    [Fact]
    public async Task Handle_WithoutProfileNorRecord_DoesNotSave()
    {
        _profileRepository.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns((Profile?)null);

        Result result = await _handler.Handle(
            Command() with { AscentId = Guid.CreateVersion7() }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithoutProfileButWithRecord_ReturnsNotFound()
    {
        _profileRepository.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns((Profile?)null);

        Result result = await _handler.Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.NotFound(UserId));
    }

    [Fact]
    public async Task Handle_WithUnknownVisibility_ReturnsVisibilityInvalid()
    {
        Result result = await _handler.Handle(Command("Unlisted"), CancellationToken.None);

        result.Error.Should().Be(ProfileAscentErrors.VisibilityInvalid);
    }

    private SyncAscentCommand Command(string visibility = nameof(AscentVisibility.Public)) =>
        new(UserId, _record.AscentId, NewDate, visibility, ProfileFactory.Now);
}
