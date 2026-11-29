namespace MineScript;

public enum Rotation
{
    Up,
    Left,
    Down,
    Right,
}

public static class RotationExtensions
{
    public const int StateCount = 4;

    public static Vector2 ToVector2(Rotation rotation)
    {
        return rotation switch
        {
            Rotation.Down => new Vector2(0, 1),
            Rotation.Up => new Vector2(0, -1),
            Rotation.Left => new Vector2(-1, 0),
            Rotation.Right => new Vector2(1, 0),
        };
    }

    public static char ToChar(Rotation rotation)
    {
        return rotation switch
        {
            Rotation.Down => 'v',
            Rotation.Up => '^',
            Rotation.Left => '<',
            Rotation.Right => '>',
        };
    }
}
