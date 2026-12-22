using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using ReMarket.Application.Transactions;

namespace ReMarket.Infrastructure.Qr;

public class QrTokenService(IConfiguration config, TimeProvider clock) : IQrTokenService
{
    private const string DomainPrefix = "remarket-qr-v1:";

    private int TtlMinutes => int.TryParse(config["QrSettings:TtlMinutes"], out var m) && m > 0 ? m : 15;

    private byte[] GetKey()
    {
        var secret = config["QrSettings:Secret"];
        if (string.IsNullOrEmpty(secret))
            secret = config["JwtSettings:Secret"];

        if (string.IsNullOrEmpty(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("QrSettings:Secret (or JwtSettings:Secret) must be at least 32 bytes.");

        return Encoding.UTF8.GetBytes(secret);
    }

    public QrTokenResult Generate(Guid listingId, Guid offerId, Guid sellerId, Guid buyerId, decimal finalPrice)
    {
        var expiresAt = clock.GetUtcNow().UtcDateTime.AddMinutes(TtlMinutes);
        var payload = new QrDealPayload(listingId, offerId, sellerId, buyerId, finalPrice, expiresAt);
        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        var payloadB64 = Base64UrlEncode(jsonBytes);
        var signature = HMACSHA256.HashData(GetKey(), Encoding.UTF8.GetBytes(DomainPrefix + payloadB64));
        return new QrTokenResult($"{payloadB64}.{Base64UrlEncode(signature)}", expiresAt);
    }

    public QrVerifyResult Verify(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return new QrVerifyResult(false, Error: "QR token is required.");

        var parts = token.Split('.');
        if (parts.Length != 2 || string.IsNullOrEmpty(parts[0]) || string.IsNullOrEmpty(parts[1]))
            return new QrVerifyResult(false, Error: "Invalid QR token format.");

        byte[] actualSig;
        try
        {
            actualSig = Base64UrlDecode(parts[1]);
        }
        catch (FormatException)
        {
            return new QrVerifyResult(false, Error: "Invalid QR token encoding.");
        }

        var expectedSig = HMACSHA256.HashData(GetKey(), Encoding.UTF8.GetBytes(DomainPrefix + parts[0]));
        if (!CryptographicOperations.FixedTimeEquals(expectedSig, actualSig))
            return new QrVerifyResult(false, Error: "Invalid QR token signature.");

        QrDealPayload? payload;
        try
        {
            var jsonBytes = Base64UrlDecode(parts[0]);
            payload = JsonSerializer.Deserialize<QrDealPayload>(jsonBytes);
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return new QrVerifyResult(false, Error: "Invalid QR token payload.");
        }

        if (payload is null
            || payload.ListingId == Guid.Empty
            || payload.OfferId == Guid.Empty
            || payload.SellerId == Guid.Empty
            || payload.BuyerId == Guid.Empty)
            return new QrVerifyResult(false, Error: "Invalid QR token payload.");

        if (clock.GetUtcNow().UtcDateTime >= payload.ExpiresAtUtc)
            return new QrVerifyResult(false, Error: "QR token has expired.");

        return new QrVerifyResult(true, Payload: payload);
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            0 => "",
            _ => throw new FormatException("Invalid base64url length.")
        };
        return Convert.FromBase64String(padded);
    }
}
