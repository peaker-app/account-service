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
    private readonly IRelationshipDirectory _relationshipDirectory = Substitute.For<IRelationshipDirectory>();
    private readonly SearchProfilesQueryHandler _handler;

    public SearchProfilesQueryHandlerTests() =>
        _handler = new SearchProfilesQueryHandler(_reader, _relationshipDirectory, ProfileFactory.AvatarUrlSigner());

    [Theory]
    [InlineData(null)]
    [InlineData(" a ")]
    public async Task Handle_WithATermOutOfRange_ReturnsSearchQueryInvalid(string? term)
    {
        Result<PagedResult<ProfileCardResponse>> result =
            await _handler.Handle(new SearchProfilesQuery(term, FirstPage, RequesterId: null), CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.SearchQueryInvalid);
    }

    [Fact]
    public async Task Handle_WithAPageSizeOverTheLimit_ReturnsAValidationError()
    {
        Result<PagedResult<ProfileCardResponse>> result = await _handler.Handle(
            new SearchProfilesQuery("ruben", new PageRequest(1, PageRequest.MaxSize + 1), RequesterId: null), CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_TrimsTheTermBeforeSearching()
    {
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([], 1, 20, 0));

        await _handler.Handle(new SearchProfilesQuery("  ruben  ", FirstPage, RequesterId: null), CancellationToken.None);

        await _reader.Received(1).SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SignsTheAvatarOfAPrivateProfileWithThePrivateLifetime()
    {
        ProfileCardRow row = new(Guid.CreateVersion7(), "Rubén", "ruben", "avatar-1", ProfileVisibility.Private);
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([row], 1, 20, 1));

        Result<PagedResult<ProfileCardResponse>> result =
            await _handler.Handle(new SearchProfilesQuery("ruben", FirstPage, RequesterId: null), CancellationToken.None);

        result.Value.Items.Single().AvatarUrl.Should()
            .Be(ProfileFactory.SignedUrlFor("avatar-1", TimeSpan.FromMinutes(10)));
    }

    [Fact]
    public async Task Handle_WithASession_LeavesOutTheProfilesBlockedWithTheRequester()
    {
        Guid requester = Guid.CreateVersion7();
        ProfileCardRow blocked = new(Guid.CreateVersion7(), "Ruben A", "ruben-a", null, ProfileVisibility.Public);
        ProfileCardRow visible = new(Guid.CreateVersion7(), "Ruben B", "ruben-b", null, ProfileVisibility.Public);
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([blocked, visible], 1, 20, 2));
        _relationshipDirectory.FindBlockedAsync(requester, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlySet<Guid>>(new HashSet<Guid> { blocked.UserId }));

        Result<PagedResult<ProfileCardResponse>> result =
            await _handler.Handle(new SearchProfilesQuery("ruben", FirstPage, requester), CancellationToken.None);

        result.Value.Items.Select(card => card.UserId).Should().Equal(visible.UserId);
    }

    [Fact]
    public async Task Handle_WithTheDirectoryDown_ExcludesNothing()
    {
        Guid requester = Guid.CreateVersion7();
        ProfileCardRow row = new(Guid.CreateVersion7(), "Ruben", "ruben", null, ProfileVisibility.Public);
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([row], 1, 20, 1));
        _relationshipDirectory.FindBlockedAsync(requester, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlySet<Guid>>(ProfileErrors.RelationshipDirectoryUnavailable));

        Result<PagedResult<ProfileCardResponse>> result =
            await _handler.Handle(new SearchProfilesQuery("ruben", FirstPage, requester), CancellationToken.None);

        result.Value.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_WithoutASession_NeverAsksTheDirectory()
    {
        _reader.SearchAsync("ruben", FirstPage, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<ProfileCardRow>([], 1, 20, 0));

        await _handler.Handle(new SearchProfilesQuery("ruben", FirstPage, RequesterId: null), CancellationToken.None);

        await _relationshipDirectory.DidNotReceiveWithAnyArgs().FindBlockedAsync(default, default!, default);
    }
}
