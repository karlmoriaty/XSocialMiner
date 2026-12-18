// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using System.Globalization;

namespace XSocialMiner.Core;

public sealed record LogLine
{
    public required string RemoteIp { get; init; }
    public required string SessionId { get; init; }
    public required DateTimeOffset Time { get; init; }
    public required string Method { get; init; }
    public required string Path { get; init; }
    public required string Protocol { get; init; }
    public required int Status { get; init; }
    public required long Bytes { get; init; }
    public required string Referer { get; init; }
    public required string UserAgent { get; init; }
    public required double RequestTime { get; init; }

    public string ToLine()
    {
        var stamp = Time.ToString("dd/MMM/yyyy:HH:mm:ss", CultureInfo.InvariantCulture);
        var offset = Time.Offset;
        var sign = offset < TimeSpan.Zero ? '-' : '+';
        var abs = offset.Duration();
        var zone = string.Concat(
            sign,
            abs.Hours.ToString("00", CultureInfo.InvariantCulture),
            abs.Minutes.ToString("00", CultureInfo.InvariantCulture));

        return string.Concat(
            RemoteIp, " - ", SessionId, " [", stamp, " ", zone, "] \"",
            Method, " ", Path, " ", Protocol, "\" ",
            Status.ToString(CultureInfo.InvariantCulture), " ",
            Bytes.ToString(CultureInfo.InvariantCulture), " \"",
            Referer, "\" \"", UserAgent, "\" ",
            RequestTime.ToString("0.000", CultureInfo.InvariantCulture));
    }
}
