// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using System.Globalization;

namespace XSocialMiner.LogGen;

public sealed class GeneratorOptions
{
    public int Days { get; set; } = 3;
    public int RowsPerDay { get; set; } = 35000;
    public int Seed { get; set; } = 20261214;
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string OutDir { get; set; } = "data";
    public string TaskNo { get; set; } = "KM-0239";
    public int SessionsPerDay { get; set; } = 2500;
    public SortedDictionary<int, double> StatusMix { get; set; } = DefaultStatusMix();

    public static SortedDictionary<int, double> DefaultStatusMix() => new()
    {
        [200] = 0.900,
        [404] = 0.050,
        [412] = 0.025,
        [429] = 0.010,
        [500] = 0.005,
        [599] = 0.010
    };

    public static GeneratorOptions Parse(string[] args)
    {
        var options = new GeneratorOptions();
        for (var i = 0; i < args.Length; i++)
        {
            var key = args[i];
            string Next()
            {
                if (i + 1 >= args.Length)
                {
                    throw new ArgumentException($"参数 {key} 缺少取值");
                }

                return args[++i];
            }

            switch (key)
            {
                case "--days":
                    options.Days = int.Parse(Next(), CultureInfo.InvariantCulture);
                    break;
                case "--rows-per-day":
                    options.RowsPerDay = int.Parse(Next(), CultureInfo.InvariantCulture);
                    break;
                case "--seed":
                    options.Seed = int.Parse(Next(), CultureInfo.InvariantCulture);
                    break;
                case "--start":
                    options.StartDate = DateOnly.ParseExact(Next(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    break;
                case "--out":
                    options.OutDir = Next();
                    break;
                case "--task":
                    options.TaskNo = Next();
                    break;
                case "--sessions":
                    options.SessionsPerDay = int.Parse(Next(), CultureInfo.InvariantCulture);
                    break;
                case "--status-mix":
                    options.StatusMix = ParseStatusMix(Next());
                    break;
                default:
                    throw new ArgumentException($"未知参数 {key}");
            }
        }

        if (options.Days <= 0 || options.RowsPerDay <= 0)
        {
            throw new ArgumentException("--days 与 --rows-per-day 必须为正数");
        }

        if (options.SessionsPerDay <= 0)
        {
            throw new ArgumentException("--sessions 必须为正数");
        }

        return options;
    }

    private static SortedDictionary<int, double> ParseStatusMix(string text)
    {
        var mix = new SortedDictionary<int, double>();
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (pair.Length != 2)
            {
                throw new ArgumentException($"状态码配比格式错误：{part}");
            }

            var status = int.Parse(pair[0].Trim(), CultureInfo.InvariantCulture);
            var weight = double.Parse(pair[1].Trim(), CultureInfo.InvariantCulture);
            if (status is < 100 or > 599 || weight < 0)
            {
                throw new ArgumentException($"状态码配比取值非法：{part}");
            }

            mix[status] = weight;
        }

        if (mix.Count == 0 || mix.Values.Sum() <= 0)
        {
            throw new ArgumentException("状态码配比不能为空");
        }

        return mix;
    }
}
