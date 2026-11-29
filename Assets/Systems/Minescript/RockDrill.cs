namespace MineScript;

public class RockDrill : Drill
{
    public override bool CanMine(WallType type)
    {
        return type == WallType.MineableWall;
    }

    public RockDrill(int durability) : base(durability)
    {
    }
}
