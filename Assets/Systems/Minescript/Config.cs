using System.Collections.Generic;
using System.Linq;
using Avalonia.Xaml.Interactions.Custom;

namespace Minescript;

public enum EnergyValues
{
    IDLE,
    MOVE,
    TURN,
    MINE,
    DRILL_GOLD,
    DRILL_WALL,
    PLACE,
}
    
public class Config
{   
    public bool UseEnergy { private set; get; } = false;
    public bool UseDrillDurability { private set; get; } = false;
    public readonly Dictionary<EnergyValues, int> EnergyValues = new Dictionary<EnergyValues, int>();
    public readonly List<int> Batteries = new List<int>();
    public readonly List<int> GoldDrillDurability = new();
    public readonly List<int> WallDrillDurability = new();
    public float WrongDrillMultiplier { private set; get; } = 1.25f;

    public Config(List<int> energyValues,  List<int> batteryValues, List<int> goldDrillDurability, List<int> wallDrillValues, int wrongDrillMultiplier = 1)
    {
        UseEnergy = true;
        UseDrillDurability = true;
        EnergyValues.Add(Minescript.EnergyValues.IDLE, energyValues[0]);
        EnergyValues.Add(Minescript.EnergyValues.MOVE, energyValues[1]);
        EnergyValues.Add(Minescript.EnergyValues.TURN, energyValues[2]);
        EnergyValues.Add(Minescript.EnergyValues.MINE, energyValues[3]);
        EnergyValues.Add(Minescript.EnergyValues.DRILL_GOLD, energyValues[4]);
        EnergyValues.Add(Minescript.EnergyValues.DRILL_WALL, energyValues[5]);
        EnergyValues.Add(Minescript.EnergyValues.PLACE, energyValues[6]);
        Batteries.AddRange(batteryValues);
        GoldDrillDurability.AddRange(goldDrillDurability);
        WallDrillDurability.AddRange(wallDrillValues);
        WrongDrillMultiplier = wrongDrillMultiplier;
    }

    public void Apply(PowerConfig powerConfig)
    {
        EnergyValues[Minescript.EnergyValues.MOVE] = powerConfig.Movement;
        EnergyValues[Minescript.EnergyValues.DRILL_GOLD] = powerConfig.DrillingGold;
        EnergyValues[Minescript.EnergyValues.DRILL_WALL] = powerConfig.DrillingWall;
        EnergyValues[Minescript.EnergyValues.TURN] = powerConfig.Rotation;
        EnergyValues[Minescript.EnergyValues.PLACE] = powerConfig.PlaceSupport;
    }
}