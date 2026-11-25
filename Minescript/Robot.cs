namespace Minescript;

public class Robot
{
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
                if (_currentDrill is WallDrill)
                {
                    DrainBattery(EnergyValues.DRILL);
                    _currentDrill.DrainDurability();
                    return;
                }
                DrainBattery(EnergyValues.DRILL, Global.configInstance != null ? Global.configInstance.WrongDrillMultiplier : 1);
                _currentDrill.DrainDurability();
                return;
            case WALL_TYPES.GOLD_WALL:
                if (_currentDrill is GoldDrill)
                {
                    DrainBattery(EnergyValues.DRILL);
                    _currentDrill.DrainDurability();
                    return;
                }
                DrainBattery(EnergyValues.DRILL, Global.configInstance != null ? Global.configInstance.WrongDrillMultiplier : 1);
                _currentDrill.DrainDurability();
                return;
        }

        throw new E_CANNOT_MINE();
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
        if (Global.configInstance?.UseEnergy == true)
            _battery -= Global.configInstance.EnergyValues[value] * multiplier;
    }

    public void Rotate()
    {
        _rotation += 1;
        DrainBattery(EnergyValues.TURN);
        if ((int)_rotation == 4)
        {
            _rotation = 0;
        }
    }

    public void MineHere()
    {
        if (_currentDrill is WallDrill)
        {
            var mult = Global.configInstance?.UseEnergy == true ? Global.configInstance.WrongDrillMultiplier : 1;
            DrainBattery(EnergyValues.DRILL, mult);
            return;
        }
        DrainBattery(EnergyValues.DRILL);
        
    }
}