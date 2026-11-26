namespace Minescript;

public class WallDrill : Drill
{
    public override bool CanMine(WALL_TYPES type)
    {
        return type == WALL_TYPES.MINEABLE_WALL;
    }
    
    public WallDrill(int  durability) : base(durability)
    {
    }
}