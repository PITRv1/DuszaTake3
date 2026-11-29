namespace MineScript;

public abstract class Drill
{
    private int _durability;
    public abstract bool CanMine(WallType type);
    protected Drill(int durability)
    {
        _durability = durability;
        MaxDurability = durability;
    }

    public int MaxDurability { get; }
    public int Durability => _durability;
    public double RemainingPercent => MaxDurability <= 0 ? 0 : System.Math.Max(0, _durability) * 100.0 / MaxDurability;

    public bool IsDrained => _durability <= 0;
    public void DrainDurability()
    {
        _durability--;
    }
    public void DrainDurability(int amount)
    {
        _durability -= amount;
    }
}

public enum DrillType
{
    Rock = 1,
    Gold = 2
}
