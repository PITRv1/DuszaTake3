namespace Minescript;

public abstract class Drill
{
    private int _durability;
    public abstract bool CanMine(WALL_TYPES type);
    protected Drill(int durability)
    {
        _durability = durability;
    }
    public bool IsDrained => _durability <= 0;
    public void DrainBattery()
    {
        _durability--;
    }
    public void DrainBattery(int durability)
    {
        _durability -= durability;
    }
}

public enum DRILL_TYPES
{
    GOLD_DRILL,
    WALL_DRILL
}