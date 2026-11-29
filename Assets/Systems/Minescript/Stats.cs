using System.Collections.Generic;

namespace MineScript;

public class Stats
{
    private int _batteryChanged   = 0;
    private int _goldDrillChanged = 0;
    private int _rockDrillChanged = 0;
    private int _goldMined        = 0;

    private readonly List<double> _batteryPercent   = new();
    private readonly List<double> _rockDrillPercent = new();
    private readonly List<double> _goldDrillPercent = new();
    
    public void IncrementBatteryChanged() => _batteryChanged++;
    public void IncrementGoldDrillChanged() => _goldDrillChanged++;
    public void IncrementRockDrillChanged() => _rockDrillChanged++;
    public void IncrementGoldMined() => _goldMined++;
    
    public int GoldMined => _goldMined;
    public int BatteryChanged => _batteryChanged;
    public int GoldDrillChanged => _goldDrillChanged;
    public int RockDrillChanged => _rockDrillChanged;

    public IReadOnlyList<double> BatteryPercent => _batteryPercent;
    public IReadOnlyList<double> RockDrillPercent => _rockDrillPercent;
    public IReadOnlyList<double> GoldDrillPercent => _goldDrillPercent;

    public void RecordSample(double batteryPercent, double rockDrillPercent, double goldDrillPercent)
    {
        _batteryPercent.Add(batteryPercent);
        _rockDrillPercent.Add(rockDrillPercent);
        _goldDrillPercent.Add(goldDrillPercent);
    }

    public void Reset()
    {
        _batteryChanged = 0;
        _goldDrillChanged = 0;
        _rockDrillChanged = 0;
        _goldMined = 0;
        ResetHistory();
    }

    public void ResetHistory()
    {
        _batteryPercent.Clear();
        _rockDrillPercent.Clear();
        _goldDrillPercent.Clear();
    }
}