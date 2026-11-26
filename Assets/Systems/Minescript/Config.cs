using System.Collections.Generic;
using System.Linq;
using Avalonia.Xaml.Interactions.Custom;

namespace Minescript;

public enum EnergyValues
{
    MOVE,
    DRILL,
    TURN,
    PLACE,
    CHANGE
}
    
public class Config
{   
    public bool UseEnergy { private set; get; } = false;
    public bool UseDrillDurability { private set; get; } = false;
    public readonly Dictionary<EnergyValues, int> EnergyValues = new Dictionary<EnergyValues, int>();
    public readonly Stack<int> Batteries = new Stack<int>();
    public readonly List<int> GoldDrillDurability = new();
    public readonly List<int> WallDrillDurability = new();
    public int WrongDrillMultiplier { private set; get; } = 1;

    public Config(List<int> energyValues,  List<int> batteryValues, List<int> rockDrillValues, List<int> wallDrillValues, int wrongDrillMultiplier = 1)
    {
        UseEnergy = true;
        UseDrillDurability = true;
        EnergyValues.Add(Minescript.EnergyValues.MOVE, energyValues[0]);
        EnergyValues.Add(Minescript.EnergyValues.DRILL, energyValues[1]);
        EnergyValues.Add(Minescript.EnergyValues.TURN, energyValues[2]);
        EnergyValues.Add(Minescript.EnergyValues.PLACE, energyValues[3]);
        EnergyValues.Add(Minescript.EnergyValues.CHANGE, energyValues[4]);
        batteryValues.Reverse();
        foreach (var x in batteryValues)
        {
            Batteries.Push(x);
        }
        GoldDrillDurability.AddRange(rockDrillValues);
        WallDrillDurability.AddRange(wallDrillValues);
        WrongDrillMultiplier = wrongDrillMultiplier;
    }

    public void Apply(PowerConfig powerConfig)
    {
        EnergyValues[Minescript.EnergyValues.MOVE] = powerConfig.Movement;
        EnergyValues[Minescript.EnergyValues.DRILL] = powerConfig.Drilling;
        EnergyValues[Minescript.EnergyValues.TURN] = powerConfig.Rotation;
        EnergyValues[Minescript.EnergyValues.PLACE] = powerConfig.PlaceSupport;
        EnergyValues[Minescript.EnergyValues.CHANGE] = powerConfig.DrillSwitch;
    }
}