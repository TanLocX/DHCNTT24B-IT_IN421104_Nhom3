using FluentAssertions;
using Microsoft.Extensions.Configuration;
using ReMarket.Infrastructure.Qr;
using ReMarket.Tests.Support;

namespace ReMarket.Tests.Transactions;

public class QrTokenServiceTests
{
    private const string SecretA = "qr-secret-key-at-least-32-bytes-long-A";
    private const string SecretB = "qr-secret-key-at-least-32-bytes-long-B";

    private static QrTokenService BuildService(
        ManualClock clock, string? qrSecret = SecretA, string? jwtSecret = null, string ttlMinutes = "15") =>
        new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["QrSettings:Secret"] = qrSecret,
            ["QrSettings:TtlMinutes"] = ttlMinutes,
            ["JwtSettings:Secret"] = jwtSecret
        }).Build(), clock);

    private static (Guid listingId, Guid offerId, Guid sellerId, Guid buyerId) Ids() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void GenerateAndVerify_Within15Minutes_ReturnsValidPayload()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        var svc = BuildService(clock);
        var (listingId, offerId, sellerId, buyerId) = Ids();

        var qr = svc.Generate(listingId, offerId, sellerId, buyerId, 250_000m);

        var immediate = svc.Verify(qr.Token);
        immediate.IsValid.Should().BeTrue();
        immediate.Payload!.ListingId.Should().Be(listingId);
        immediate.Payload.OfferId.Should().Be(offerId);
        immediate.Payload.SellerId.Should().Be(sellerId);
        immediate.Payload.BuyerId.Should().Be(buyerId);
        immediate.Payload.FinalPrice.Should().Be(250_000m);
        immediate.Payload.ExpiresAtUtc.Should().Be(qr.ExpiresAtUtc);

        clock.Advance(TimeSpan.FromMinutes(14) + TimeSpan.FromSeconds(59));
        svc.Verify(qr.Token).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Verify_After15Minutes1Second_ReturnsExpired()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        var svc = BuildService(clock);
        var (listingId, offerId, sellerId, buyerId) = Ids();

        var qr = svc.Generate(listingId, offerId, sellerId, buyerId, 150_000m);
        clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));

        var result = svc.Verify(qr.Token);
        result.IsValid.Should().BeFalse();
        result.Error.Should().Contain("expired");
    }

    [Fact]
    public void Verify_WhenPayloadTampered_ReturnsInvalidSignature()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        var svc = BuildService(clock);
        var (listingId, offerId, sellerId, buyerId) = Ids();

        var parts = svc.Generate(listingId, offerId, sellerId, buyerId, 150_000m).Token.Split('.');
        var forgedPayload = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{\"tampered\":true}"))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        var result = svc.Verify($"{forgedPayload}.{parts[1]}");
        result.IsValid.Should().BeFalse();
        result.Error.Should().Contain("signature");
    }

    [Fact]
    public void Verify_WhenSignatureTampered_ReturnsInvalidSignature()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        var svc = BuildService(clock);
        var (listingId, offerId, sellerId, buyerId) = Ids();

        var parts = svc.Generate(listingId, offerId, sellerId, buyerId, 150_000m).Token.Split('.');
        var last = parts[1][^1] == 'A' ? 'B' : 'A';
        var result = svc.Verify($"{parts[0]}.{parts[1][..^1]}{last}");

        result.IsValid.Should().BeFalse();
        result.Error.Should().Contain("signature");
    }

    [Fact]
    public void Verify_WithDifferentSecret_ReturnsInvalidSignature()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        var (listingId, offerId, sellerId, buyerId) = Ids();
        var token = BuildService(clock, SecretA).Generate(listingId, offerId, sellerId, buyerId, 150_000m).Token;

        var result = BuildService(clock, SecretB).Verify(token);
        result.IsValid.Should().BeFalse();
        result.Error.Should().Contain("signature");
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("a.b.c")]
    [InlineData("!!!.???")]
    public void Verify_WithMalformedToken_ReturnsInvalid(string token) =>
        BuildService(new ManualClock(DateTimeOffset.UtcNow)).Verify(token).IsValid.Should().BeFalse();

    [Fact]
    public void Generate_FallsBackToJwtSecret_WhenQrSecretEmpty()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));
        var svc = BuildService(clock, qrSecret: "", jwtSecret: SecretB);
        var (listingId, offerId, sellerId, buyerId) = Ids();

        var qr = svc.Generate(listingId, offerId, sellerId, buyerId, 99_000m);
        svc.Verify(qr.Token).IsValid.Should().BeTrue();
    }
}
