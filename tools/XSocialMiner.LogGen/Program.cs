// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using XSocialMiner.LogGen;

try
{
    var options = GeneratorOptions.Parse(args);
    var generator = new AccessLogGenerator(options);
    var summaries = generator.Run();

    Console.WriteLine($"task={options.TaskNo} days={options.Days} rowsPerDay={options.RowsPerDay} seed={options.Seed}");
    Console.WriteLine($"out={Path.GetFullPath(options.OutDir)}");

    foreach (var summary in summaries)
    {
        var mix = string.Join(",", summary.StatusCounts.Select(pair => $"{pair.Key}={pair.Value}"));
        Console.WriteLine($"{summary.Date:yyyy-MM-dd} rows={summary.Rows} sessions={summary.Sessions} status[{mix}] -> {summary.File}");
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[error] {ex.Message}");
    return 1;
}
