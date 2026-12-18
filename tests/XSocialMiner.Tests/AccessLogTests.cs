// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using XSocialMiner.Core;
using XSocialMiner.LogGen;

namespace XSocialMiner.Tests;

public class LogParserTests
{
    private const string Sample =
        "192.168.30.11 - sess-KM0239-20261215T093000-01 [15/Dec/2026:09:30:00 +0800] \"GET /x/web-interface/view?bvid=BV1xx411c7mD HTTP/1.1\" 200 18432 \"-\" \"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36\" 0.352";

    [Fact]
    public void Parse_ValidLine_ReturnsOk()
    {
        var result = LogParser.Parse(Sample, out var line);

        Assert.Equal(LogValidation.Ok, result);
        Assert.NotNull(line);
        Assert.Equal("192.168.30.11", line!.RemoteIp);
        Assert.Equal("sess-KM0239-20261215T093000-01", line.SessionId);
        Assert.Equal(200, line.Status);
        Assert.Equal(18432, line.Bytes);
        Assert.Equal(0.352, line.RequestTime, 3);
        Assert.Equal(TimeSpan.FromHours(8), line.Time.Offset);
        Assert.Equal(new DateTime(2026, 12, 15, 9, 30, 0), line.Time.DateTime);
    }

    [Fact]
    public void ToLine_RoundTrips()
    {
        Assert.Equal(LogValidation.Ok, LogParser.Parse(Sample, out var line));
        Assert.Equal(Sample, line!.ToLine());
    }

    [Theory]
    [InlineData("", LogValidation.EmptyLine)]
    [InlineData("192.168.30.11 - sess-x", LogValidation.BadFieldCount)]
    [InlineData("192.168.30.11 - sess-x [32/Foo/2026:09:30:00 +0800] \"GET /a HTTP/1.1\" 200 1 \"-\" \"UA\" 0.1", LogValidation.BadTime)]
    [InlineData("192.168.30.11 - sess-x [15/Dec/2026:09:30:00 +0800] \"GET /a HTTP/1.1\" 700 1 \"-\" \"UA\" 0.1", LogValidation.BadStatus)]
    [InlineData("192.168.30.11 - sess-x [15/Dec/2026:09:30:00 +0800] \"GET /a HTTP/1.1\" 200 -1 \"-\" \"UA\" 0.1", LogValidation.BadBytes)]
    [InlineData("192.168.30.11 - sess-x [15/Dec/2026:09:30:00 +0800] \"FETCH /a HTTP/1.1\" 200 1 \"-\" \"UA\" 0.1", LogValidation.BadRequest)]
    [InlineData("192.168.30.11 - sess-x [15/Dec/2026:09:30:00 +0800] \"GET a HTTP/1.1\" 200 1 \"-\" \"UA\" 0.1", LogValidation.BadPath)]
    [InlineData("192.168.30.11 - sess-x [15/Dec/2026:09:30:00 +0800] \"GET /a HTTP/1.1\" 200 1 \"-\" \"\" 0.1", LogValidation.BadUserAgent)]
    [InlineData("192.168.30.11 - sess-x [15/Dec/2026:09:30:00 +0800] \"GET /a HTTP/1.1\" 200 1 \"-\" \"UA\" abc", LogValidation.BadRequestTime)]
    public void Parse_InvalidLine_ReturnsReason(string raw, LogValidation expected)
    {
        Assert.Equal(expected, LogParser.Parse(raw, out var line));
        Assert.Null(line);
    }
}

public class GeneratorTests
{
    private static GeneratorOptions Options(int rows = 2000) => new()
    {
        Days = 1,
        RowsPerDay = rows,
        Seed = 42,
        StartDate = new DateOnly(2026, 12, 15),
        OutDir = Path.Combine(Path.GetTempPath(), "xsm-tests-" + Guid.NewGuid().ToString("N")),
        SessionsPerDay = 120
    };

    [Fact]
    public void Run_ProducesParseableLinesAndCounts()
    {
        var options = Options();
        try
        {
            var summaries = new AccessLogGenerator(options).Run();
            var summary = Assert.Single(summaries);

            Assert.Equal(2000, summary.Rows);
            Assert.Equal(120, summary.Sessions);

            var lines = File.ReadAllLines(summary.File);
            Assert.Equal(2000, lines.Length);

            foreach (var raw in lines)
            {
                Assert.Equal(LogValidation.Ok, LogParser.Parse(raw, out _));
            }

            Assert.True(summary.StatusCounts.ContainsKey(200));
            Assert.True(summary.StatusCounts.Keys.Any(code => code >= 400));
            Assert.Equal(summary.Rows, summary.StatusCounts.Values.Sum());
        }
        finally
        {
            if (Directory.Exists(options.OutDir))
            {
                Directory.Delete(options.OutDir, true);
            }
        }
    }

    [Fact]
    public void Run_WithSameSeed_IsReproducible()
    {
        var first = Options();
        var second = Options();
        second.OutDir = Path.Combine(Path.GetTempPath(), "xsm-tests-" + Guid.NewGuid().ToString("N"));

        try
        {
            var a = new AccessLogGenerator(first).Run();
            var b = new AccessLogGenerator(second).Run();

            var linesA = File.ReadAllLines(a[0].File);
            var linesB = File.ReadAllLines(b[0].File);
            Assert.Equal(linesA, linesB);
        }
        finally
        {
            foreach (var dir in new[] { first.OutDir, second.OutDir })
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }
    }

    [Fact]
    public void Run_CoversAllHours()
    {
        var options = Options(4000);
        try
        {
            var summary = new AccessLogGenerator(options).Run()[0];
            var hours = File.ReadAllLines(summary.File)
                .Select(raw => LogParser.Parse(raw, out var line) == LogValidation.Ok ? line!.Time.Hour : -1)
                .Distinct()
                .Count();

            Assert.Equal(24, hours);
        }
        finally
        {
            if (Directory.Exists(options.OutDir))
            {
                Directory.Delete(options.OutDir, true);
            }
        }
    }
}
