namespace MineScript;

public class GoldDrill : Drill
{
    public override bool CanMine(WallType type)
    {
        return type == WallType.GoldWall;
    }

    public GoldDrill(int durability) : base(durability)
    {
    }
}
