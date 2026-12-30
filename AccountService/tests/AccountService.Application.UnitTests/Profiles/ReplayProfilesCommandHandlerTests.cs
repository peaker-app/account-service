using AccountService.Application.Profiles.ReplayProfiles;
using AccountService.Application.UnitTests.TestData;
using AccountService.Domain.Profiles;
using AccountService.Domain.Profiles.Events;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AccountService.Application.UnitTests.Profiles;

public sealed class ReplayProfilesCommandHandlerTests
{
    private readonly IProfileRepository _repository = Substitute.For<IProfileRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ReplayProfilesCommandHandler _handler;

    public ReplayProfilesCommandHandlerTests() => _handler = new ReplayProfilesCommandHandler(_repository, _unitOfWork);

    [Fact]
    public async Task Handle_ReadsPagesUntilOneComesBackShort()
    {
        Profile[] first = [Cleared(), Cleared()];
        Profile[] second = [Cleared()];
        _repository.ListPageAsync(0, 2, Arg.Any<CancellationToken>()).Returns(first);
        _repository.ListPageAsync(2, 2, Arg.Any<CancellationToken>()).Returns(second);

        Result<ProfileReplayResponse> result =
            await _handler.Handle(new ReplayProfilesCommand(2), CancellationToken.None);

        result.Value.ProfilesRepublished.Should().Be(3);
    }

    [Fact]
    public async Task Handle_RaisesProfileUpdatedOnEveryProfile()
    {
        Profile profile = Cleared();
        _repository.ListPageAsync(0, 10, Arg.Any<CancellationToken>()).Returns([profile]);

        await _handler.Handle(new ReplayProfilesCommand(10), CancellationToken.None);

        profile.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ProfileUpdatedDomainEvent>();
    }

    [Fact]
    public async Task Handle_WithNoProfiles_DoesNotSave()
    {
        _repository.ListPageAsync(0, 10, Arg.Any<CancellationToken>()).Returns(Array.Empty<Profile>());

        await _handler.Handle(new ReplayProfilesCommand(10), CancellationToken.None);

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static Profile Cleared()
    {
        Profile profile = ProfileFactory.For(Guid.CreateVersion7());
        profile.ClearDomainEvents();

        return profile;
    }
}
