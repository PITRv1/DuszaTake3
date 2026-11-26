using System.Collections.Generic;

namespace Minescript;

public class Stats
{
    private int _batteryChanged   = 0;
    private int _goldDrillChanged = 0;
    private int _wallDrillChanged = 0;
    private int _goldMined        = 0;

    private readonly List<double> _batteryPercent   = new();
    private readonly List<double> _wallDrillPercent = new();
    private readonly List<double> _goldDrillPercent = new();
    
    public void IncrementBatteryChanged() => _batteryChanged++;
    public void IncrementGoldDrillChanged() => _goldDrillChanged++;
    public void IncrementWallDrillChanged() => _wallDrillChanged++;
    public void IncrementGoldMined() => _goldMined++;
    
    public int GoldMined => _goldMined;
    public int BatteryChanged => _batteryChanged;
    public int GoldDrillChanged => _goldDrillChanged;
    public int WallDrillChanged => _wallDrillChanged;

    public IReadOnlyList<double> BatteryPercent => _batteryPercent;
    public IReadOnlyList<double> WallDrillPercent => _wallDrillPercent;
    public IReadOnlyList<double> GoldDrillPercent => _goldDrillPercent;

    public void RecordSample(double batteryPercent, double wallDrillPercent, double goldDrillPercent)
    {
        _batteryPercent.Add(batteryPercent);
        _wallDrillPercent.Add(wallDrillPercent);
        _goldDrillPercent.Add(goldDrillPercent);
    }

    public void Reset()
    {
        _batteryChanged = 0;
        _goldDrillChanged = 0;
        _wallDrillChanged = 0;
        _goldMined = 0;
        ResetHistory();
    }

    public void ResetHistory()
    {
        _batteryPercent.Clear();
        _wallDrillPercent.Clear();
        _goldDrillPercent.Clear();
    }
}