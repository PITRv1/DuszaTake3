namespace Minescript;

public class Robot
{
    private const int DrillDurabilityDecrease = 1;
    private const double WrongDrillDurabilityMultiplier = 1.25;
    private Rotation _rotation;
    private Vector2 _position;
    private GoldDrill _goldDrill;
    private WallDrill _wallDrill;
    private Drill _currentDrill;
    private int _battery;
    
    public Robot(Rotation rotation, Vector2 position)
    {
        _rotation = rotation;
        _position = position;
    }

    public Robot(Rotation rotation, Vector2 position, GoldDrill goldDrill, WallDrill wallDrill, int battery)
    {
        _rotation = rotation;
        _position = position;
        _goldDrill = goldDrill;
        _wallDrill = wallDrill;
        _battery = battery;
        _currentDrill = wallDrill;
    }
    
    public int GetBattery() => _battery;
    public Drill GetCurrentDrill() => _currentDrill;
    public Drill GetGoldDrill() => _goldDrill;
    public Drill GetWallDrill() => _wallDrill;
    public int GetCurrentDrillIndex() => _currentDrill is GoldDrill ? 1 : 0;
    public string GetCurrentDrillName() => _currentDrill is GoldDrill ? "Gold" : "Wall";
    public void DrainBattery()
    {
        _battery--;
    }
    public void DrainBattery(int battery)
    {
        _battery -= battery;
    }
    public void ResetBattery()
    {
        if (Global.configInstance?.UseEnergy == true)
            _battery = Global.configInstance.Batteries.Pop();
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

    public void ChangeDrill(int value)
    {
        DrainBattery(EnergyValues.CHANGE);
        _currentDrill = value == 0 ? _wallDrill : _goldDrill;
    }

    public void DrainWallDrill(int battery)
    {
        _wallDrill.DrainDurability(battery);
    }

    public void DrainGoldDrill(int battery)
    {
        _wallDrill.DrainDurability(battery);
    }

    public void PlaceSupport()
    {
        DrainBattery(EnergyValues.PLACE);
    } 

    public void Drill(WALL_TYPES type)
    {
        if (_currentDrill.IsDrained)
        {
            throw new E_DRILL_BROKE();
        }
        switch (type)
        {
            case WALL_TYPES.NON_MINEABLE_WALL:
                throw new E_CANNOT_BREAK();
            case WALL_TYPES.MINEABLE_WALL:
            case WALL_TYPES.GOLD_WALL:
                UseDrill(type);
                return;
        }

        throw new E_CANNOT_MINE();
    }

    private void UseDrill(WALL_TYPES type)
    {
        bool correct = _currentDrill.CanMine(type);
        int multiplier = 1;
        if (!correct && Global.configInstance != null) multiplier = Global.configInstance.WrongDrillMultiplier;
        DrainBattery(EnergyValues.DRILL, multiplier);

        double decrease = DrillDurabilityDecrease;
        if (!correct) decrease *= WrongDrillDurabilityMultiplier;
        _currentDrill.DrainDurability((int)System.Math.Ceiling(decrease));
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

    private void DrainBattery(EnergyValues value, int multiplier = 1)
    {
        if (Global.configInstance?.UseEnergy != true) return;

        int cost = Global.configInstance.EnergyValues[value] * multiplier;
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

    public void MineHere()
    {
        Drill(WALL_TYPES.GOLD_WALL);
    }
}