using System.Collections.Generic;

namespace Minescript;

public class Robot
{
    private const int DrillDurabilityDecrease = 1;
    private const double WrongDrillDurabilityMultiplier = 1.25;
    private Rotation _rotation;
    private Vector2 _position;
    private GoldDrill _goldDrill;
    private WallDrill _wallDrill;
    private Stack<int> _batteries = new();
    private int _battery;
    
    public Robot(Rotation rotation, Vector2 position)
    {
        _rotation = rotation;
        _position = position;
    }

    public Robot(Rotation rotation, Vector2 position, GoldDrill goldDrill, WallDrill wallDrill, List<int> batteries)
    {
        _rotation = rotation;
        _position = position;
        _goldDrill = goldDrill;
        _wallDrill = wallDrill;
        for (var i = batteries.Count - 1; i >= 0; i--)
        {
            _batteries.Push(batteries[i]);
        }

        ResetBattery();
    }
    
    public int GetBatteriesAmount() => _batteries.Count;
    public int GetBattery() => _battery;
    public Drill GetGoldDrill() => _goldDrill;
    public Drill GetWallDrill() => _wallDrill;
    public void DrainBattery()
    {
        _battery--;
    }
    public void DrainBattery(int battery)
    {
        _battery -= battery;
    }
    public void DrainBattery(EnergyValues value)
    {
        if (Global.configInstance?.UseEnergy == true)
            _battery -= Global.configInstance.EnergyValues[value];
    }
    public void ResetBattery()
    {
        if (Global.configInstance?.UseEnergy == true)
            if (_batteries.Count > 0)
                _battery = _batteries.Pop();
            else
                throw new E_NO_BATTERIES();
        Global.statsInstance?.IncrementBatteryChanged();
    }

    public void DrainGoldDrill()
    {
        _goldDrill.DrainDurability();
    }

    public void DrainWallDrill()
    {
        _wallDrill.DrainDurability();
    }

    // public void ChangeDrill(int value)
    // {
    //     DrainBattery(EnergyValues.CHANGE);
    // }

    public void DrainWallDrill(int battery)
    {
        _wallDrill.DrainDurability(battery);
    }

    public void DrainGoldDrill(int battery)
    {
        _goldDrill.DrainDurability(battery);
    }

    public void PlaceSupport()
    {
        DrainBattery(EnergyValues.PLACE);
    } 

    public void Drill(WALL_TYPES type, DRILL_TYPES drillType)
    {
        Drill drill = drillType == DRILL_TYPES.GOLD_DRILL ? _goldDrill : _wallDrill;
        if (drill.IsDrained)
        {
            throw new E_DRILL_USE_AFTER_BREAKING();
        }
        switch (type)
        {
            case WALL_TYPES.NON_MINEABLE_WALL:
                throw new E_CANNOT_BREAK();
            case WALL_TYPES.MINEABLE_WALL:
            case WALL_TYPES.GOLD_WALL:
                UseDrill(type, drill);
                return;
        }
        throw new E_NO_WALL();
    }

    private void UseDrill(WALL_TYPES type, Drill drill)
    {
        bool correct = drill.CanMine(type);
        float multiplier = 1;
        if (!correct && Global.configInstance != null) multiplier = Global.configInstance.WrongDrillMultiplier;
        DrainBattery(drill is GoldDrill ? EnergyValues.DRILL_GOLD : EnergyValues.DRILL_WALL, multiplier);

        double decrease = DrillDurabilityDecrease;
        if (!correct) decrease *= WrongDrillDurabilityMultiplier;
        drill.DrainDurability((int)System.Math.Ceiling(decrease));
    }
    
    public Vector2 GetPosition() => _position;
    public Rotation GetRotation() => _rotation;

    public Vector2 InFront()
    {
        return _position + RotationExtensions.RotationToVector2(_rotation);
    }
    
    public void StepForward()
    {
        DrainBattery(EnergyValues.MOVE);
        _position += RotationExtensions.RotationToVector2(_rotation);
    }

    private void DrainBattery(EnergyValues value, float multiplier = 1)
    {
        if (Global.configInstance?.UseEnergy != true) return;

        int cost = (int)(Global.configInstance.EnergyValues[value] * multiplier);
        if (_battery - cost < 0) throw new E_NO_ENERGY();

        _battery -= cost;
    }

    public void Rotate()
    {
        DrainBattery(EnergyValues.TURN);
        _rotation += 1;
        if ((int)_rotation == 4)
        {
            _rotation = 0;
        }
    }

    // public void MineHere()
    // {
    //     Drill(WALL_TYPES.GOLD_WALL);
    // }
}