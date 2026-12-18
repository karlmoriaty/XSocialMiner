// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using System.Globalization;
using System.Text;
using XSocialMiner.Core;

namespace XSocialMiner.LogGen;

public sealed record DaySummary(DateOnly Date, int Rows, int Sessions, string File, IReadOnlyDictionary<int, int> StatusCounts);

public sealed class AccessLogGenerator
{
    private static readonly double[] HourWeights =
    [
        0.020, 0.012, 0.008, 0.006, 0.005, 0.006,
        0.012, 0.025, 0.038, 0.052, 0.058, 0.056,
        0.050, 0.052, 0.056, 0.055, 0.052, 0.048,
        0.050, 0.058, 0.065, 0.070, 0.060, 0.038
    ];

    private static readonly string[] UserAgents =
    [
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36 Edg/130.0.0.0",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Safari/605.1.15",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:133.0) Gecko/20100101 Firefox/133.0"
    ];

    private static readonly (string Ip, double Weight)[] Nodes =
    [
        ("192.168.30.11", 0.60),
        ("192.168.30.12", 0.20),
        ("192.168.30.13", 0.20)
    ];

    private static readonly string BvChars = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

    private readonly GeneratorOptions _options;
    private readonly double[] _hourCdf;
    private readonly double[] _statusCdf;
    private readonly int[] _statusCodes;

    public AccessLogGenerator(GeneratorOptions options)
    {
        _options = options;
        _hourCdf = BuildCdf(HourWeights, HourWeights.Sum());

        var total = options.StatusMix.Values.Sum();
        _statusCodes = options.StatusMix.Keys.ToArray();
        _statusCdf = BuildCdf(options.StatusMix.Values.ToArray(), total);
    }

    public IReadOnlyList<DaySummary> Run()
    {
        Directory.CreateDirectory(_options.OutDir);
        var summaries = new List<DaySummary>();

        for (var day = 0; day < _options.Days; day++)
        {
            var date = _options.StartDate.AddDays(day);
            var rng = new Random(unchecked(_options.Seed + (day * 97)));
            summaries.Add(GenerateDay(date, rng));
        }

        return summaries;
    }

    private DaySummary GenerateDay(DateOnly date, Random rng)
    {
        var rows = _options.RowsPerDay;
        var statusCounts = new SortedDictionary<int, int>();
        var times = new DateTimeOffset[rows];
        var statuses = new int[rows];

        for (var i = 0; i < rows; i++)
        {
            var u = (i + rng.NextDouble()) / rows;
            times[i] = TimeFromUniform(date, u);
            statuses[i] = PickStatus(rng);
            statusCounts[statuses[i]] = statusCounts.GetValueOrDefault(statuses[i]) + 1;
        }

        var sessionIds = BuildSessionIds(date, rng, times);
        var fileName = Path.Combine(_options.OutDir, $"access-{date:yyyyMMdd}.log");

        using var writer = new StreamWriter(fileName, false, new UTF8Encoding(false));
        writer.NewLine = "\n";

        for (var i = 0; i < rows; i++)
        {
            var status = statuses[i];
            var line = new LogLine
            {
                RemoteIp = PickNode(rng),
                SessionId = sessionIds[i],
                Time = times[i],
                Method = "GET",
                Path = BuildPath(rng, status),
                Protocol = "HTTP/1.1",
                Status = status,
                Bytes = BuildBytes(rng, status),
                Referer = BuildReferer(rng),
                UserAgent = UserAgents[rng.Next(UserAgents.Length)],
                RequestTime = BuildRequestTime(rng, status)
            };

            writer.WriteLine(line.ToLine());
        }

        writer.Flush();

        return new DaySummary(
            date,
            rows,
            sessionIds.Distinct().Count(),
            fileName,
            new SortedDictionary<int, int>(statusCounts));
    }

    private string[] BuildSessionIds(DateOnly date, Random rng, DateTimeOffset[] times)
    {
        var rows = times.Length;
        var sessionCount = Math.Min(_options.SessionsPerDay, rows);
        var sizes = new int[sessionCount];
        var baseSize = rows / sessionCount;
        var extra = rows % sessionCount;

        for (var i = 0; i < sessionCount; i++)
        {
            sizes[i] = baseSize + (i < extra ? 1 : 0);
        }

        for (var i = sessionCount - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (sizes[i], sizes[j]) = (sizes[j], sizes[i]);
        }

        var ids = new string[rows];
        var cursor = 0;
        var code = _options.TaskNo.Replace("-", "");

        for (var s = 0; s < sessionCount; s++)
        {
            var start = times[cursor];
            var id = string.Create(
                CultureInfo.InvariantCulture,
                $"sess-{code}-{start:yyyyMMddTHHmmss}-{(s + 1) % 100:00}");

            for (var k = 0; k < sizes[s]; k++)
            {
                ids[cursor + k] = id;
            }

            cursor += sizes[s];
        }

        return ids;
    }

    private DateTimeOffset TimeFromUniform(DateOnly date, double u)
    {
        var hour = 0;
        while (hour < 23 && u >= _hourCdf[hour])
        {
            hour++;
        }

        var lower = hour == 0 ? 0 : _hourCdf[hour - 1];
        var span = _hourCdf[hour] - lower;
        var within = span <= 0 ? 0 : (u - lower) / span;
        var seconds = (hour * 3600) + (within * 3600);
        if (seconds >= 86400)
        {
            seconds = 86399.999;
        }

        var midnight = new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, TimeSpan.FromHours(8));
        return midnight.AddSeconds(seconds);
    }

    private int PickStatus(Random rng)
    {
        var u = rng.NextDouble();
        for (var i = 0; i < _statusCdf.Length; i++)
        {
            if (u < _statusCdf[i])
            {
                return _statusCodes[i];
            }
        }

        return _statusCodes[^1];
    }

    private static string PickNode(Random rng)
    {
        var u = rng.NextDouble();
        var cumulative = 0.0;
        foreach (var (ip, weight) in Nodes)
        {
            cumulative += weight;
            if (u < cumulative)
            {
                return ip;
            }
        }

        return Nodes[0].Ip;
    }

    private string BuildPath(Random rng, int status)
    {
        var bvid = BuildBvid(rng);

        if (status == 404)
        {
            return rng.Next(2) == 0
                ? $"/x/web-interface/view?bvid={bvid}"
                : $"/video/{bvid}";
        }

        if (status == 412)
        {
            return rng.Next(2) == 0
                ? "/x/web-interface/ranking/v2?rid=0&type=all"
                : "/x/web-interface/search/type?search_type=video&keyword=hadoop";
        }

        var pick = rng.NextDouble();
        return pick switch
        {
            < 0.40 => $"/x/web-interface/view?bvid={bvid}",
            < 0.65 => $"/x/v2/reply?type=1&oid={rng.Next(100000, 99999999)}&pn={rng.Next(1, 6)}&ps=20&sort=2",
            < 0.80 => $"/x/player/online/total?bvid={bvid}&cid={rng.Next(100000, 9999999)}",
            < 0.88 => "/x/web-interface/ranking/v2?rid=0&type=all",
            < 0.95 => $"/x/web-interface/popular?ps=20&pn={rng.Next(1, 6)}",
            _ => $"/x/space/wbi/acc/info?mid={rng.Next(100000, 99999999)}"
        };
    }

    private static string BuildBvid(Random rng)
    {
        var builder = new StringBuilder("BV", 12);
        for (var i = 0; i < 10; i++)
        {
            builder.Append(BvChars[rng.Next(BvChars.Length)]);
        }

        return builder.ToString();
    }

    private static long BuildBytes(Random rng, int status) => status switch
    {
        200 => rng.Next(8000, 95000),
        404 => rng.Next(0, 400),
        412 => rng.Next(120, 900),
        429 => rng.Next(0, 300),
        500 => rng.Next(200, 2000),
        599 => 0,
        _ => rng.Next(0, 5000)
    };

    private static double BuildRequestTime(Random rng, int status) => status switch
    {
        200 => 0.04 + (rng.NextDouble() * 1.1),
        404 => 0.02 + (rng.NextDouble() * 0.12),
        412 => 0.20 + (rng.NextDouble() * 1.3),
        429 => 0.05 + (rng.NextDouble() * 0.25),
        500 => 0.30 + (rng.NextDouble() * 1.7),
        599 => 5.0 + (rng.NextDouble() * 10.0),
        _ => 0.05 + (rng.NextDouble() * 1.5)
    };

    private static string BuildReferer(Random rng)
    {
        if (rng.NextDouble() < 0.7)
        {
            return "-";
        }

        return $"https://www.bilibili.com/video/{BuildBvid(rng)}";
    }

    private static double[] BuildCdf(double[] weights, double total)
    {
        var cdf = new double[weights.Length];
        var running = 0.0;
        for (var i = 0; i < weights.Length; i++)
        {
            running += weights[i] / total;
            cdf[i] = running;
        }

        cdf[^1] = 1.0;
        return cdf;
    }
}
