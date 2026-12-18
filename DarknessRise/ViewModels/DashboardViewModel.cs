// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using System;
using System.IO;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DarknessRise.Data;

namespace DarknessRise.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly ReportRepository _repository;

    public DashboardViewModel()
    {
        _repository = new ReportRepository(ResolveConnectionString());
    }

    private static string ResolveConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("XLOG_MYSQL");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        var local = Path.Combine(AppContext.BaseDirectory, "mysql.conn");
        if (File.Exists(local))
        {
            var text = File.ReadAllText(local).Trim();
            if (text.Length > 0)
            {
                return text;
            }
        }

        return "Server=198.168.30.13;Port=3306;Database=xlog_report;User Id=hive;Password=;AllowPublicKeyRetrieval=true;SslMode=None;";
    }

    public ObservableCollection<string> Days { get; } = new();

    public ObservableCollection<BarItem> HourBars { get; } = new();

    public ObservableCollection<BarItem> UrlBars { get; } = new();

    public ObservableCollection<BarItem> StatusBars { get; } = new();

    public ObservableCollection<BarItem> NodeBars { get; } = new();

    public ObservableCollection<TrendItem> TrendItems { get; } = new();

    public ObservableCollection<DetailRow> Details { get; } = new();

    public ObservableCollection<string> StatusFilters { get; } = new() { "全部", "200", "404", "412", "429", "500", "599" };

    [ObservableProperty]
    private string _selectedDay = string.Empty;

    [ObservableProperty]
    private string _selectedStatus = "全部";

    [ObservableProperty]
    private string _pv = "-";

    [ObservableProperty]
    private string _uv = "-";

    [ObservableProperty]
    private string _avgPages = "-";

    [ObservableProperty]
    private string _errRate = "-";

    [ObservableProperty]
    private string _detailSummary = "明细 0 条";

    [ObservableProperty]
    private string _statusMessage = "准备就绪";

    [ObservableProperty]
    private bool _isBusy;

    public async Task InitializeAsync()
    {
        try
        {
            IsBusy = true;
            var days = await _repository.GetDaysAsync();
            Days.Clear();
            foreach (var day in days)
            {
                Days.Add(day);
            }

            if (Days.Count > 0)
            {
                SelectedDay = Days[0];
                await LoadAsync();
            }
            else
            {
                StatusMessage = "结果库暂无数据";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"连接失败：{ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedDay))
        {
            return;
        }

        try
        {
            IsBusy = true;
            var kpi = await _repository.GetKpiAsync(SelectedDay);
            if (kpi is null)
            {
                StatusMessage = $"{SelectedDay} 无数据";
                return;
            }

            Pv = kpi.Pv.ToString("N0");
            Uv = kpi.Uv.ToString("N0");
            AvgPages = kpi.AvgPages.ToString("0.00");
            ErrRate = $"{kpi.ErrRate:0.00}%";

            var trend = await _repository.GetTrendAsync();
            TrendItems.Clear();
            var maxPv = Math.Max(1, trend.Count == 0 ? 1 : trend.Max(t => t.Pv));
            foreach (var item in trend)
            {
                TrendItems.Add(new TrendItem(
                    item.Dt,
                    item.Pv,
                    item.Uv,
                    Math.Max(6.0, 120.0 * item.Pv / maxPv),
                    Math.Max(4.0, 120.0 * item.Uv / maxPv)));
            }

            var hours = await _repository.GetHoursAsync(SelectedDay);
            HourBars.Clear();
            var maxHour = Math.Max(1, hours.Count == 0 ? 1 : hours.Max(h => h.Pv));
            foreach (var row in hours)
            {
                HourBars.Add(new BarItem($"{row.Hour:00}", row.Pv, 110.0 * row.Pv / maxHour));
            }

            var urls = await _repository.GetUrlsAsync(SelectedDay);
            UrlBars.Clear();
            var maxUrl = Math.Max(1, urls.Count == 0 ? 1 : urls.Max(u => u.Pv));
            foreach (var row in urls)
            {
                var name = row.UrlPath.Length > 34 ? row.UrlPath[..34] + "…" : row.UrlPath;
                UrlBars.Add(new BarItem(name, row.Pv, 260.0 * row.Pv / maxUrl));
            }

            var statuses = await _repository.GetStatusAsync(SelectedDay);
            StatusBars.Clear();
            var maxStatus = Math.Max(1, statuses.Count == 0 ? 1 : statuses.Max(s => s.Cnt));
            foreach (var row in statuses)
            {
                StatusBars.Add(new BarItem($"{row.Status}", row.Cnt, 150.0 * row.Cnt / maxStatus, $"{row.Ratio:0.00}%"));
            }

            var nodes = await _repository.GetNodesAsync(SelectedDay);
            NodeBars.Clear();
            var maxNode = Math.Max(1, nodes.Count == 0 ? 1 : nodes.Max(n => n.Pv));
            foreach (var row in nodes)
            {
                NodeBars.Add(new BarItem(row.NodeIp, row.Pv, 160.0 * row.Pv / maxNode));
            }

            await LoadDetailsAsync();
            StatusMessage = $"{SelectedDay} 已加载";
        }
        catch (Exception ex)
        {
            StatusMessage = $"查询失败：{ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadDetailsAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedDay))
        {
            return;
        }

        try
        {
            var status = int.TryParse(SelectedStatus, out var parsed) ? parsed : 0;
            var (total, rows) = await _repository.GetDetailsAsync(SelectedDay, status, 100);
            Details.Clear();
            foreach (var row in rows)
            {
                Details.Add(row);
            }

            DetailSummary = status > 0
                ? $"{SelectedDay} 状态码 {status} 共 {total:N0} 条，显示前 {rows.Count} 条"
                : $"{SelectedDay} 明细共 {total:N0} 条，显示前 {rows.Count} 条";
        }
        catch (Exception ex)
        {
            DetailSummary = $"明细查询失败：{ex.Message}";
        }
    }

    partial void OnSelectedDayChanged(string value)
    {
        _ = LoadAsync();
    }

    partial void OnSelectedStatusChanged(string value)
    {
        _ = LoadDetailsAsync();
    }
}

public sealed record BarItem(string Label, long Value, double Size, string? Note = null);

public sealed record TrendItem(string Dt, long Pv, long Uv, double PvSize, double UvSize);
