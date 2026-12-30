using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.GetProfileCards;
using AccountService.Application.Profiles.SearchProfiles;
using AccountService.Application.UnitTests.TestData;
using AccountService.Domain.Profiles;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AccountService.Application.UnitTests.Profiles;

public sealed class GetProfileCardsQueryHandlerTests
{
    private readonly IProfileSearchReader _reader = Substitute.For<IProfileSearchReader>();
    private readonly GetProfileCardsQueryHandler _handler;

    public GetProfileCardsQueryHandlerTests() =>
        _handler = new GetProfileCardsQueryHandler(_reader, ProfileFactory.AvatarUrlSigner());

    [Fact]
    public async Task Handle_WithMoreThanTheMaximumIds_ReturnsCardsTooManyIds()
    {
        Guid[] ids = [.. Enumerable.Range(0, ProfileSearch.MaxCardIds + 1).Select(_ => Guid.CreateVersion7())];

        Result<IReadOnlyList<ProfileCardResponse>> result =
            await _handler.Handle(new GetProfileCardsQuery(ids), CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.CardsTooManyIds);
    }

    [Fact]
    public async Task Handle_WithoutIds_ReturnsAnEmptyListWithoutReading()
    {
        Result<IReadOnlyList<ProfileCardResponse>> result =
            await _handler.Handle(new GetProfileCardsQuery([]), CancellationToken.None);

        result.Value.Should().BeEmpty();
        await _reader.DidNotReceiveWithAnyArgs().FindCardsAsync(default!, default);
    }

    [Fact]
    public async Task Handle_MapsEachRowToACard()
    {
        Guid userId = Guid.CreateVersion7();
        _reader.FindCardsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([new ProfileCardRow(userId, "Rubén", "ruben", null, ProfileVisibility.Public)]);

        Result<IReadOnlyList<ProfileCardResponse>> result =
            await _handler.Handle(new GetProfileCardsQuery([userId]), CancellationToken.None);

        result.Value.Should().ContainSingle().Which.Should()
            .Be(new ProfileCardResponse(userId, "Rubén", "ruben", null, "Public"));
    }
}
