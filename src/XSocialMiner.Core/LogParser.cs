// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using System.Globalization;

namespace XSocialMiner.Core;

public enum LogValidation
{
    Ok,
    EmptyLine,
    BadFieldCount,
    BadTime,
    BadStatus,
    BadBytes,
    BadRequest,
    BadPath,
    BadUserAgent,
    BadRequestTime
}

public static class LogParser
{
    private static readonly string[] AllowedMethods = ["GET", "POST", "HEAD"];

    public static LogValidation Parse(string rawLine, out LogLine? line)
    {
        line = null;
        if (string.IsNullOrWhiteSpace(rawLine))
        {
            return LogValidation.EmptyLine;
        }

        var text = rawLine.TrimEnd('\r', '\n');
        var pos = 0;

        string? NextToken()
        {
            while (pos < text.Length && text[pos] == ' ')
            {
                pos++;
            }

            if (pos >= text.Length)
            {
                return null;
            }

            var start = pos;
            while (pos < text.Length && text[pos] != ' ')
            {
                pos++;
            }

            return text[start..pos];
        }

        string? NextQuoted()
        {
            while (pos < text.Length && text[pos] == ' ')
            {
                pos++;
            }

            if (pos >= text.Length || text[pos] != '"')
            {
                return null;
            }

            pos++;
            var start = pos;
            while (pos < text.Length && text[pos] != '"')
            {
                pos++;
            }

            if (pos >= text.Length)
            {
                return null;
            }

            var value = text[start..pos];
            pos++;
            return value;
        }

        var ip = NextToken();
        var ident = NextToken();
        var session = NextToken();
        while (pos < text.Length && text[pos] == ' ')
        {
            pos++;
        }

        if (ip is null || ident != "-" || session is null || pos >= text.Length || text[pos] != '[')
        {
            return LogValidation.BadFieldCount;
        }

        var close = text.IndexOf(']', pos);
        if (close < 0)
        {
            return LogValidation.BadFieldCount;
        }

        var timeText = text[(pos + 1)..close];
        pos = close + 1;

        var request = NextQuoted();
        if (request is null)
        {
            return LogValidation.BadFieldCount;
        }

        var statusText = NextToken();
        var bytesText = NextToken();
        var referer = NextQuoted();
        var agent = NextQuoted();
        var elapsedText = NextToken();

        if (statusText is null || bytesText is null || referer is null || agent is null || elapsedText is null)
        {
            return LogValidation.BadFieldCount;
        }

        if (!DateTimeOffset.TryParseExact(
                timeText,
                ["dd/MMM/yyyy:HH:mm:ss zzz", "dd/MMM/yyyy:HH:mm:ss zz"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var time))
        {
            return LogValidation.BadTime;
        }

        if (!int.TryParse(statusText, NumberStyles.None, CultureInfo.InvariantCulture, out var status)
            || status is < 100 or > 599)
        {
            return LogValidation.BadStatus;
        }

        if (!long.TryParse(bytesText, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) || bytes < 0)
        {
            return LogValidation.BadBytes;
        }

        if (!double.TryParse(elapsedText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var elapsed)
            || elapsed < 0)
        {
            return LogValidation.BadRequestTime;
        }

        var requestParts = request.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (requestParts.Length != 3 || !AllowedMethods.Contains(requestParts[0]))
        {
            return LogValidation.BadRequest;
        }

        if (!requestParts[1].StartsWith('/'))
        {
            return LogValidation.BadPath;
        }

        if (string.IsNullOrWhiteSpace(agent))
        {
            return LogValidation.BadUserAgent;
        }

        line = new LogLine
        {
            RemoteIp = ip,
            SessionId = session,
            Time = time,
            Method = requestParts[0],
            Path = requestParts[1],
            Protocol = requestParts[2],
            Status = status,
            Bytes = bytes,
            Referer = referer,
            UserAgent = agent,
            RequestTime = elapsed
        };

        return LogValidation.Ok;
    }
}
