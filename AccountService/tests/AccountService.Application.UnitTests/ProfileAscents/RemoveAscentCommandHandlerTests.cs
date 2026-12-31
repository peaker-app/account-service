using AccountService.Application.ProfileAscents;
using AccountService.Application.ProfileAscents.RemoveAscent;
using AccountService.Application.UnitTests.TestData;
using AccountService.Domain.ProfileAscents;
using AccountService.Domain.Profiles;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AccountService.Application.UnitTests.ProfileAscents;

public sealed class RemoveAscentCommandHandlerTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    private readonly IProfileRepository _profileRepository = Substitute.For<IProfileRepository>();
    private readonly IProfileAscentRepository _ascentRepository = Substitute.For<IProfileAscentRepository>();
    private readonly IUnprojectedAscentRepository _unprojectedRepository =
        Substitute.For<IUnprojectedAscentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly RemoveAscentCommandHandler _handler;
    private readonly Profile _profile = ProfileFactory.For(UserId);

    public RemoveAscentCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(ProfileFactory.Now);
        _profileRepository.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns(_profile);
        _handler = new RemoveAscentCommandHandler(
            _profileRepository,
            _ascentRepository,
            new AscentProjection(_ascentRepository, _unprojectedRepository, _unitOfWork, _dateTimeProvider));
        _unprojectedRepository.When(repository => repository.Add(Arg.Any<UnprojectedAscent>()))
            .Do(call =>
            {
                UnprojectedAscent known = call.ArgAt<UnprojectedAscent>(0);
                _unprojectedRepository.GetAsync(known.Id, Arg.Any<CancellationToken>()).Returns(known);
            });
    }

    [Fact]
    public async Task Handle_WhenTheRecordExists_RemovesItAndRecalculatesWithoutIt()
    {
        ProfileAscent removed = ProfileAscentFactory.For(_profile.Id, peak: ProfileAscentFactory.MontBlanc);
        ProfileAscent kept = ProfileAscentFactory.For(_profile.Id, peak: ProfileAscentFactory.Aneto);
        Given([removed, kept], removed);

        Result result = await _handler.Handle(CommandFor(removed.AscentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _ascentRepository.Received(1).Remove(removed);
        _profile.Stats.Overall.Should().BeEquivalentTo(new
        {
            TotalAscents = 1,
            HighestPeakId = ProfileAscentFactory.AnetoId
        });
    }

    [Fact]
    public async Task Handle_WhenTheLastRecordIsRemoved_LeavesTheStatsEmpty()
    {
        ProfileAscent removed = ProfileAscentFactory.For(_profile.Id);
        Given([removed], removed);

        await _handler.Handle(CommandFor(removed.AscentId), CancellationToken.None);

        _profile.Stats.Overall.Should().Be(ProfileStatsSnapshot.Empty);
    }

    [Fact]
    public async Task Handle_WhenTheRecordIsMissing_RemembersTheDeletion()
    {
        Guid ascentId = Guid.CreateVersion7();
        _ascentRepository.GetByProfileAsync(_profile.Id, Arg.Any<CancellationToken>()).Returns([]);

        Result result = await _handler.Handle(CommandFor(ascentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unprojectedRepository.Received(1).Add(
            Arg.Is<UnprojectedAscent>(known => known!.Id == ascentId && known.IsDeleted));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithoutProfileNorRecord_Succeeds()
    {
        _profileRepository.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns((Profile?)null);

        Result result = await _handler.Handle(CommandFor(Guid.CreateVersion7()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithoutProfile_ReturnsNotFound()
    {
        ProfileAscent removed = ProfileAscentFactory.For(_profile.Id);
        Given([removed], removed);
        _profileRepository.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns((Profile?)null);

        Result result = await _handler.Handle(CommandFor(removed.AscentId), CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.NotFound(UserId));
    }

    private static RemoveAscentCommand CommandFor(Guid ascentId) => new(UserId, ascentId, ProfileFactory.Now);

    private void Given(ProfileAscent[] ascents, ProfileAscent target)
    {
        _ascentRepository.ExistsByAscentIdAsync(target.AscentId, Arg.Any<CancellationToken>()).Returns(true);
        _ascentRepository.GetByProfileAsync(_profile.Id, Arg.Any<CancellationToken>()).Returns(ascents);
    }
}
