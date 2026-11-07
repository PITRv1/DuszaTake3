namespace Minescript;

public enum Rotation
{
    UP,
    LEFT,
    DOWN,
    RIGHT,
}

public static class RotationExtensions
{
    public static Vector2 RotationToVector2(Rotation rotation)
    {
        return rotation switch
        {
            Rotation.DOWN => new Vector2(0, -1),
            Rotation.UP => new Vector2(0, 1),
            Rotation.LEFT => new Vector2(-1, 0),
            Rotation.RIGHT => new Vector2(1, 0),
        };
    }

    public static int Rotations = 3;
}