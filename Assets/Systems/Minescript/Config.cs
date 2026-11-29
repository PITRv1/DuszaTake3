using System.Collections.Generic;

namespace MineScript;

public enum EnergyCost
{
    Idle,
    Move,
    Rotate,
    DrillGold,
    DrillRock,
    MineHere,
    PlaceSupport,
}

public class Config
{
    public bool EnergyEnabled { get; private set; }
    public bool DrillDurabilityEnabled { get; private set; }
    public readonly Dictionary<EnergyCost, int> EnergyCosts = new();
    public readonly List<int> Batteries = new();
    public readonly List<int> GoldDrillDurability = new();
    public readonly List<int> RockDrillDurability = new();
    public float WrongDrillMultiplier { get; private set; } = 1.25f;

    public Config(PowerConfig powerConfig, List<int> batteryValues, List<int> goldDrillDurability, List<int> rockDrillValues, float wrongDrillMultiplier = 1)
    {
        EnergyEnabled = true;
        DrillDurabilityEnabled = true;
        EnergyCosts[EnergyCost.Idle] = powerConfig.Idle;
        EnergyCosts[EnergyCost.Move] = powerConfig.Move;
        EnergyCosts[EnergyCost.Rotate] = powerConfig.Rotate;
        EnergyCosts[EnergyCost.DrillGold] = powerConfig.DrillGold;
        EnergyCosts[EnergyCost.DrillRock] = powerConfig.DrillRock;
        EnergyCosts[EnergyCost.MineHere] = powerConfig.MineHere;
        EnergyCosts[EnergyCost.PlaceSupport] = powerConfig.PlaceSupport;
        Batteries.AddRange(batteryValues);
        GoldDrillDurability.AddRange(goldDrillDurability);
        RockDrillDurability.AddRange(rockDrillValues);
        WrongDrillMultiplier = wrongDrillMultiplier;
    }

    public void Apply(PowerConfig powerConfig)
    {
        EnergyCosts[EnergyCost.Idle] = powerConfig.Idle;
        EnergyCosts[EnergyCost.Move] = powerConfig.Move;
        EnergyCosts[EnergyCost.Rotate] = powerConfig.Rotate;
        EnergyCosts[EnergyCost.DrillGold] = powerConfig.DrillGold;
        EnergyCosts[EnergyCost.DrillRock] = powerConfig.DrillRock;
        EnergyCosts[EnergyCost.MineHere] = powerConfig.MineHere;
        EnergyCosts[EnergyCost.PlaceSupport] = powerConfig.PlaceSupport;
    }
}
