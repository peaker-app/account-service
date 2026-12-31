using AccountService.Infrastructure.Messaging.Consumers;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AccountService.IntegrationTests.Messaging;

[Collection(nameof(AccountServiceCollection))]
public sealed class PeakUpdatedEndpointTests(AccountServiceApiFactory factory)
{
    [Fact]
    public void PeakUpdatedConsumer_ListensOnAQueueThatOutlivesTheProcess() =>
        IsTemporary<PeakUpdatedConsumer>().Should().BeFalse();

    [Fact]
    public void PeakCacheEvictionConsumer_ListensOnAQueuePerInstance() =>
        IsTemporary<PeakCacheEvictionConsumer>().Should().BeTrue();

    private bool IsTemporary<TConsumer>()
        where TConsumer : class, IConsumer =>
        factory.Services.GetService<IEndpointDefinition<TConsumer>>() is { IsTemporary: true };
}
