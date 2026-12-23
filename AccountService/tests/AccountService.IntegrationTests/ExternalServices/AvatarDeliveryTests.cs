using AccountService.Infrastructure.ExternalServices;
using FluentAssertions;
using Xunit;

namespace AccountService.IntegrationTests.ExternalServices;

public sealed class AvatarDeliveryTests
{
    [Fact]
    public void Sanitizing_StripsTheColourProfile() =>
        AvatarDelivery.Sanitizing().ToString().Should().Contain("strip_profile");

    [Fact]
    public void Sanitizing_UsesOnlyFlagsCloudinaryAccepts() =>
        AvatarDelivery.Sanitizing().ToString().Should().NotContain("strip_exif");

    [Fact]
    public void StoredFormat_ForcesARecodeSoTheStoredBytesAreNeverTheUploadedOnes() =>
        AvatarDelivery.StoredFormat.Should().Be("webp");

    [Theory]
    [InlineData("", true)]
    [InlineData("00112233445566778899aabbccddeeff", true)]
    [InlineData("not-a-hex-key", false)]
    [InlineData("abc", false)]
    public void CloudinaryOptions_AcceptOnlyAnEmptyOrHexAuthTokenKey(string key, bool expected) =>
        new CloudinaryOptions { AuthTokenKey = key }.HasValidAuthTokenKey.Should().Be(expected);
}
