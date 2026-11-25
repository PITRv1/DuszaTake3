namespace Minescript;

public class Robot
{
    private Rotation _rotation;
    private Vector2 _position;
    private GoldDrill _goldDrill;
    private WallDrill _wallDrill;
    private Drill _currentDrill;
    private int _battery;
    private int _batteryMax;
    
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
        _batteryMax = battery;
        _currentDrill = wallDrill;
    }
    
    public int GetBattery() => _battery;
    public int GetBatteryMax() => _batteryMax;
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
        _battery = _batteryMax;
        Stats.StatsInstance?.IncrementBatteryChanged();
    }

    public void DrainGoldDrill()
    {
        _goldDrill.DrainBattery();
    }

    public void DrainWallDrill()
    {
        _wallDrill.DrainBattery();
    }

    public void ChangeDrill(int value)
    {
        _currentDrill = value == 0 ? _wallDrill : _goldDrill;
    }

    public void DrainWallDrill(int battery)
    {
        _wallDrill.DrainBattery(battery);
    }

    public void DrainGoldDrill(int battery)
    {
        _wallDrill.DrainBattery(battery);
    }

    public void Drill(WALL_TYPES type, int drill)
    {
        Drill currentDrill = drill == 0 ? _wallDrill : _goldDrill;
        if (currentDrill.IsDrained)
        {
            throw new E_DRILL_BROKE();
        }
        switch (type)
        {
            case WALL_TYPES.NON_MINEABLE_WALL:
                throw new E_CANNOT_BREAK();
            case WALL_TYPES.MINEABLE_WALL:
                if (currentDrill is WallDrill)
                {
                    _wallDrill.DrainBattery();
                    return;
                }
                throw new E_WRONG_DRILL();
            case WALL_TYPES.GOLD_WALL:
                if (currentDrill is GoldDrill)
                {
                    Stats.StatsInstance?.IncrementBatteryChanged();
                    _goldDrill.DrainBattery();
                    return;
                }
                throw new E_WRONG_DRILL();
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
        _position += RotationExtensions.RotationToVector2(_rotation);
    }

    public void Rotate()
    {
        _rotation += 1;
        if ((int)_rotation == 4)
        {
            _rotation = 0;
        }
    }
}