namespace Minescript;

public class Stats
{
    private int _batteryChanged   = 0;
    private int _goldDrillChanged = 0;
    private int _wallDrillChanged = 0;
    private int _goldMined = 0;
    
    public void IncrementBatteryChanged() => _batteryChanged++;
    public void IncrementGoldDrillChanged() => _goldDrillChanged++;
    public void IncrementWallDrillChanged() => _wallDrillChanged++;
    public void IncrementGoldMined() => _goldMined++;
    
    public int GoldMined => _goldMined;
    public int BatteryChanged => _batteryChanged;
    public int GoldDrillChanged => _goldDrillChanged;
    public int WallDrillChanged => _wallDrillChanged;
    public static Stats StatsInstance;
    

    public Stats()
    {
        StatsInstance = this;
    }

}