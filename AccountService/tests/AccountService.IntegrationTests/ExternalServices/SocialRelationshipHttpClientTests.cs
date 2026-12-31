using AccountService.Application.Abstractions;
using AccountService.Domain.Profiles;
using AccountService.Infrastructure.ExternalServices;
using AccountService.IntegrationTests.Fakes;
using Common.Domain.Results;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Polly.CircuitBreaker;
using Xunit;

namespace AccountService.IntegrationTests.ExternalServices;

public sealed class SocialRelationshipHttpClientTests
{
    private static readonly Guid ViewerId = Guid.CreateVersion7();
    private static readonly Guid OwnerId = Guid.CreateVersion7();

    [Fact]
    public async Task GetAsync_WhenTheCircuitIsOpen_ReturnsRelationshipDirectoryUnavailable()
    {
        using StubHttpMessageHandler handler = StubHttpMessageHandler.Failing(new BrokenCircuitException());

        Result<ProfileRelationship> result =
            await DirectoryOver(handler).GetAsync(ViewerId, OwnerId, CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.RelationshipDirectoryUnavailable);
    }

    [Fact]
    public async Task FindBlockedAsync_WhenTheCircuitIsOpen_ReturnsRelationshipDirectoryUnavailable()
    {
        using StubHttpMessageHandler handler = StubHttpMessageHandler.Failing(new BrokenCircuitException());

        Result<IReadOnlySet<Guid>> result =
            await DirectoryOver(handler).FindBlockedAsync(ViewerId, [OwnerId], CancellationToken.None);

        result.Error.Should().Be(ProfileErrors.RelationshipDirectoryUnavailable);
    }

    private static SocialRelationshipHttpClient DirectoryOver(HttpMessageHandler handler) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://social-service.test/") },
            NullLogger<SocialRelationshipHttpClient>.Instance);
}
