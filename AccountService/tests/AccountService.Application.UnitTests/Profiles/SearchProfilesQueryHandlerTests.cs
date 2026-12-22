using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.SearchProfiles;
using AccountService.Application.UnitTests.TestData;
using AccountService.Domain.Profiles;
using Common.Application.Pagination;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AccountService.Application.UnitTests.Profiles;

public sealed class SearchProfilesQueryHandlerTests
{
    private static readonly PageRequest FirstPage = new(1, 20);

    private readonly IProfileSearchReader _reader = Substitute.For<IProfileSearchReader>();
    private readonly SearchProfilesQueryHandler _handler;

    public SearchProfilesQueryHandlerTests() =>
        _handler = new SearchProfilesQueryHandler(_reader, ProfileFactory.AvatarUrlSigner());

    [Theory]
    [InlineData(null)]
    [InlineData(" a ")]
    public async Task Handle_WithATermOutOfRange_ReturnsSearchQueryInvalid(string? term)
    {
        Result<PagedResult<ProfileCardResponse>> result =
            await _handler.Handle(new SearchProfilesQuery(term, FirstPage), CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.SearchQueryInvalid);
    }

    [Fact]
    public async Task Handle_WithAPageSizeOverTheLimit_ReturnsAValidationError()
    {
        Result<PagedResult<ProfileCardResponse>> result = await _handler.Handle(
            new SearchProfilesQuery("ruben", new PageRequest(1, PageRequest.MaxSize + 1)), CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_TrimsTheTermBeforeSearching()
    {
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([], 1, 20, 0));

        await _handler.Handle(new SearchProfilesQuery("  ruben  ", FirstPage), CancellationToken.None);

        await _reader.Received(1).SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SignsTheAvatarOfAPrivateProfileWithThePrivateLifetime()
    {
        ProfileCardRow row = new(Guid.CreateVersion7(), "Rubén", "ruben", "avatar-1", ProfileVisibility.Private);
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([row], 1, 20, 1));

        Result<PagedResult<ProfileCardResponse>> result =
            await _handler.Handle(new SearchProfilesQuery("ruben", FirstPage), CancellationToken.None);

        result.Value.Items.Single().AvatarUrl.Should()
            .Be(ProfileFactory.SignedUrlFor("avatar-1", TimeSpan.FromMinutes(10)));
    }
}
