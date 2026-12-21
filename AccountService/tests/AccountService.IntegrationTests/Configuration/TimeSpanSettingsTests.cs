using AccountService.Infrastructure.Maintenance;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AccountService.IntegrationTests.Configuration;

[Collection(nameof(AccountServiceCollection))]
public sealed class TimeSpanSettingsTests(AccountServiceApiFactory factory)
{
    private static readonly TimeSpan OneDay = TimeSpan.FromHours(24);

    [Fact]
    public void AvatarSweep_FromAppSettings_RunsDailyWithATwentyFourHourRetention()
    {
        AvatarSweepOptions sweep = factory.Services.GetRequiredService<IOptions<AvatarSweepOptions>>().Value;

        sweep.Should().BeEquivalentTo(new { Interval = OneDay, Retention = OneDay });
    }
}
