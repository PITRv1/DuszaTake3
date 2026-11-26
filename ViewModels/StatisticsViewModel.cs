using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using Minescript;

namespace DuszaTake3.ViewModels;

public partial class StatisticsViewModel : ViewModelBase
{
    public ObservableCollection<StatRow> Values { get; } = new();
    public ObservableCollection<double> BatteryHistory { get; } = new();
    public ObservableCollection<double> WallDrillHistory { get; } = new();
    public ObservableCollection<double> GoldDrillHistory { get; } = new();

    public StatisticsViewModel()
    {
        Refresh();
    }

    public void Refresh()
    {
        Stats? stats = Global.statsInstance;
        if (stats == null) return;

        RefreshValues(stats);
        Synchronize(BatteryHistory, stats.BatteryPercent);
        Synchronize(WallDrillHistory, stats.WallDrillPercent);
        Synchronize(GoldDrillHistory, stats.GoldDrillPercent);
    }

    private void RefreshValues(Stats stats)
    {
        PropertyInfo[] properties = typeof(Stats).GetProperties();

        foreach (PropertyInfo property in properties)
        {
            if (!IsScalar(property.PropertyType)) continue;

            string label = ToLabel(property.Name);
            StatRow? row = FindRow(label);

            if (row == null)
            {
                row = new StatRow(label);
                Values.Add(row);
            }

            object? value = property.GetValue(stats);
            row.Value = value?.ToString() ?? "";
        }
    }

    private StatRow? FindRow(string label)
    {
        foreach (StatRow row in Values)
        {
            if (row.Label == label) return row;
        }

        return null;
    }

    private static bool IsScalar(Type type) =>
        type == typeof(int) || type == typeof(long) || type == typeof(double);

    private static string ToLabel(string name)
    {
        string label = "";

        for (int i = 0; i < name.Length; i++)
        {
            char current = name[i];

            if (i > 0 && char.IsUpper(current)) label += " ";
            label += i == 0 ? char.ToUpper(current) : char.ToLower(current);
        }

        return label;
    }

    private static void Synchronize(ObservableCollection<double> target, IReadOnlyList<double> source)
    {
        if (target.Count > source.Count) target.Clear();

        for (int i = target.Count; i < source.Count; i++)
        {
            target.Add(source[i]);
        }
    }
}

public partial class StatRow : ObservableObject
{
    public string Label { get; }

    [ObservableProperty]
    public partial string Value { get; set; }

    public StatRow(string label)
    {
        Label = label;
        Value = "";
    }
}
