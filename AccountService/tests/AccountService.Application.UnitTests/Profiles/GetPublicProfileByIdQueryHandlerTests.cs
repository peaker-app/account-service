using AccountService.Application.Abstractions;
using AccountService.Application.Profiles.GetPublicProfile;
using AccountService.Application.UnitTests.TestData;
using AccountService.Domain.Profiles;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AccountService.Application.UnitTests.Profiles;

public sealed class GetPublicProfileByIdQueryHandlerTests
{
    private static readonly Guid TargetUserId = Guid.CreateVersion7();

    private readonly IProfileRepository _profileRepository = Substitute.For<IProfileRepository>();
    private readonly IRelationshipDirectory _relationshipDirectory = Substitute.For<IRelationshipDirectory>();
    private readonly GetPublicProfileByIdQueryHandler _handler;

    public GetPublicProfileByIdQueryHandlerTests() =>
        _handler = new GetPublicProfileByIdQueryHandler(
            _profileRepository,
            new PublicProfileComposer(_relationshipDirectory, ProfileFactory.AvatarUrlSigner()));

    [Fact]
    public async Task Handle_PublicProfile_ReturnsTheFullProfileToAnonymous()
    {
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>())
            .Returns(ProfileFactory.For(TargetUserId, "hiker"));

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, RequesterId: null), CancellationToken.None);

        result.Value.Stats.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_HiddenProfile_ReturnsNotFoundToEveryoneButItsOwner()
    {
        Profile profile = ProfileFactory.For(TargetUserId, "hiker");
        profile.Hide();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(profile);

        Result<PublicProfileResponse> anonymous = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, RequesterId: null), CancellationToken.None);
        Result<PublicProfileResponse> stranger = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, Guid.CreateVersion7()), CancellationToken.None);
        Result<PublicProfileResponse> owner = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, TargetUserId), CancellationToken.None);

        anonymous.Error.Should().Be(ProfileErrors.NotFound(TargetUserId));
        stranger.Error.Should().Be(ProfileErrors.NotFound(TargetUserId));
        owner.Value.ModerationStatus.Should().Be("Hidden");
        await _relationshipDirectory.DidNotReceiveWithAnyArgs().GetAsync(default, default, default);
    }

    [Fact]
    public async Task Handle_PrivateProfile_ReturnsOnlyTheCardToAnonymous()
    {
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, RequesterId: null), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { Visibility = "Private", Bio = (string?)null, Stats = (object?)null });
    }

    [Fact]
    public async Task Handle_PrivateProfile_DoesNotAskTheDirectoryForAnonymous()
    {
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());

        await _handler.Handle(new GetPublicProfileByIdQuery(TargetUserId, RequesterId: null), CancellationToken.None);

        await _relationshipDirectory.DidNotReceiveWithAnyArgs().GetAsync(default, default, default);
    }

    [Fact]
    public async Task Handle_PrivateProfile_ReturnsOnlyTheCardToANonFollower()
    {
        Guid stranger = Guid.CreateVersion7();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());
        _relationshipDirectory.GetAsync(stranger, TargetUserId, Arg.Any<CancellationToken>())
            .Returns(ProfileRelationship.Stranger);

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, stranger), CancellationToken.None);

        result.Value.Stats.Should().BeNull();
    }

    [Fact]
    public async Task Handle_PrivateProfile_ReturnsTheFullProfileToAFollower()
    {
        Guid follower = Guid.CreateVersion7();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());
        _relationshipDirectory.GetAsync(follower, TargetUserId, Arg.Any<CancellationToken>())
            .Returns(new ProfileRelationship(Follows: true, Blocked: false));

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, follower), CancellationToken.None);

        result.Value.Stats.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_PrivateProfileWithTheDirectoryDown_FallsBackToTheCard()
    {
        Guid follower = Guid.CreateVersion7();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());
        _relationshipDirectory.GetAsync(follower, TargetUserId, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<ProfileRelationship>(ProfileErrors.RelationshipDirectoryUnavailable));

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, follower), CancellationToken.None);

        result.Value.Stats.Should().BeNull();
    }

    [Fact]
    public async Task Handle_PrivateProfile_ReturnsTheFullProfileToTheOwner()
    {
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, TargetUserId), CancellationToken.None);

        result.Value.Stats.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_TheRequesterBlockedTheOwner_ReturnsTheBlockedCard()
    {
        Guid blocker = Guid.CreateVersion7();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>())
            .Returns(ProfileFactory.For(TargetUserId, "hiker"));
        _relationshipDirectory.GetAsync(blocker, TargetUserId, Arg.Any<CancellationToken>())
            .Returns(new ProfileRelationship(Follows: false, Blocked: true, BlockedByViewer: true));

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, blocker), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { BlockedByViewer = true, Bio = (string?)null, Stats = (object?)null, CountryCode = (string?)null });
        result.Value.Slug.Should().Be("hiker");
    }

    [Fact]
    public async Task Handle_PublicProfileWithABlockedRequester_ReturnsNotFound()
    {
        Guid blocked = Guid.CreateVersion7();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>())
            .Returns(ProfileFactory.For(TargetUserId, "hiker"));
        _relationshipDirectory.GetAsync(blocked, TargetUserId, Arg.Any<CancellationToken>())
            .Returns(new ProfileRelationship(Follows: false, Blocked: true));

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, blocked), CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_PublicProfileWithTheDirectoryDown_ServesTheFullProfile()
    {
        Guid requester = Guid.CreateVersion7();
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>())
            .Returns(ProfileFactory.For(TargetUserId, "hiker"));
        _relationshipDirectory.GetAsync(requester, TargetUserId, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<ProfileRelationship>(ProfileErrors.RelationshipDirectoryUnavailable));

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, requester), CancellationToken.None);

        result.Value.Stats.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_OwnProfile_NeverAsksTheDirectory()
    {
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns(PrivateProfile());

        await _handler.Handle(new GetPublicProfileByIdQuery(TargetUserId, TargetUserId), CancellationToken.None);

        await _relationshipDirectory.DidNotReceiveWithAnyArgs().GetAsync(default, default, default);
    }

    [Fact]
    public async Task Handle_MissingProfile_ReturnsNotFound()
    {
        _profileRepository.GetByUserIdAsync(TargetUserId, Arg.Any<CancellationToken>()).Returns((Profile?)null);

        Result<PublicProfileResponse> result = await _handler.Handle(
            new GetPublicProfileByIdQuery(TargetUserId, RequesterId: null), CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    private static Profile PrivateProfile()
    {
        Profile profile = ProfileFactory.For(TargetUserId, "hiker");
        profile.UpdateDetails(new ProfileDetails(
            DisplayName.Create("hiker").Value, null, null, ProfileVisibility.Private));

        return profile;
    }
}
