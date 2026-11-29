using System.Collections.Generic;

namespace MineScript;

public class Robot
{
    private const int DrillDurabilityDecrease = 1;
    private const double WrongDrillDurabilityMultiplier = 1.25;
    private Rotation _rotation;
    private Vector2 _position;
    private GoldDrill _goldDrill;
    private RockDrill _rockDrill;
    private Stack<int> _batteries = new();
    private int _battery;

    public Robot(Rotation rotation, Vector2 position)
    {
        _rotation = rotation;
        _position = position;
    }

    public Robot(Rotation rotation, Vector2 position, GoldDrill goldDrill, RockDrill rockDrill, List<int> batteries)
    {
        _rotation = rotation;
        _position = position;
        _goldDrill = goldDrill;
        _rockDrill = rockDrill;
        for (var i = batteries.Count - 1; i >= 0; i--)
        {
            _batteries.Push(batteries[i]);
        }

        ResetBattery();
    }

    public int GetBatteryCount() => _batteries.Count;
    public int GetBatteryLevel() => _battery;
    public Drill GetGoldDrill() => _goldDrill;
    public Drill GetRockDrill() => _rockDrill;

    public void DrainEnergy(EnergyCost cost, float multiplier = 1)
    {
        if (Global.configInstance?.EnergyEnabled != true) return;

        int amount = (int)(Global.configInstance.EnergyCosts[cost] * multiplier);
        if (_battery - amount < 0) throw new NoEnergyError();

        _battery -= amount;
    }

    public void ResetBattery()
    {
        if (Global.configInstance?.EnergyEnabled == true)
            if (_batteries.Count > 0)
                _battery = _batteries.Pop();
            else
                throw new NoBatteriesError();
        Global.statsInstance?.IncrementBatteryChanged();
    }

    public void DrainGoldDrill()
    {
        _goldDrill.DrainDurability();
    }

    public void DrainRockDrill()
    {
        _rockDrill.DrainDurability();
    }

    // public void ChangeDrill(int value)
    // {
    //     DrainEnergy(EnergyCost.DrillRock);
    // }

    public void DrainRockDrill(int amount)
    {
        _rockDrill.DrainDurability(amount);
    }

    public void DrainGoldDrill(int amount)
    {
        _goldDrill.DrainDurability(amount);
    }

    public void PlaceSupport()
    {
        DrainEnergy(EnergyCost.PlaceSupport);
    }

    public void Drill(WallType type, DrillType drillType)
    {
        Drill drill = drillType == DrillType.Gold ? _goldDrill : _rockDrill;
        if (drill.IsDrained)
        {
            throw new DrillBrokeError();
        }
        switch (type)
        {
            case WallType.NonMineableWall:
                throw new CannotBreakError();
            case WallType.MineableWall:
            case WallType.GoldWall:
                UseDrill(type, drill);
                return;
        }
        throw new NoWallError();
    }

    private void UseDrill(WallType type, Drill drill)
    {
        bool correct = drill.CanMine(type);
        float multiplier = 1;
        if (!correct && Global.configInstance != null) multiplier = Global.configInstance.WrongDrillMultiplier;
        DrainEnergy(type == WallType.GoldWall ? EnergyCost.DrillGold : EnergyCost.DrillRock, multiplier);

        double decrease = DrillDurabilityDecrease;
        if (!correct) decrease *= WrongDrillDurabilityMultiplier;
        drill.DrainDurability((int)System.Math.Ceiling(decrease));
    }

    public Vector2 GetPosition() => _position;
    public Rotation GetRotation() => _rotation;

    public Vector2 InFront()
    {
        return _position + RotationExtensions.ToVector2(_rotation);
    }

    public void StepForward()
    {
        DrainEnergy(EnergyCost.Move);
        _position += RotationExtensions.ToVector2(_rotation);
    }

    public void Rotate()
    {
        DrainEnergy(EnergyCost.Rotate);
        _rotation += 1;
        if ((int)_rotation == RotationExtensions.StateCount)
        {
            _rotation = 0;
        }
    }

    // public void MineHere()
    // {
    //     Drill(WallType.GoldWall, DrillType.Gold);
    // }
}
