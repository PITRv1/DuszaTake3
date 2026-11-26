namespace Minescript;

public class GoldDrill : Drill
{
    public override bool CanMine(WALL_TYPES type)
    {
        return type == WALL_TYPES.GOLD_WALL;
    }
    
    public GoldDrill(int  durability) : base(durability)
    {
    }
}