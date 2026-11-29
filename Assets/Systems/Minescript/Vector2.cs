namespace MineScript;

public struct Vector2
{
    public int X;
    public int Y;

    public Vector2(int x, int y)
    {
        X = x;
        Y = y;
    }

    public static Vector2 operator +(Vector2 left, Vector2 right)
    {
        return new Vector2(left.X + right.X, left.Y + right.Y);
    }

    public static bool operator ==(Vector2 left, Vector2 right)
    {
        return left.X == right.X && left.Y == right.Y;
    }

    public static bool operator !=(Vector2 left, Vector2 right)
    {
        return left.X != right.X || left.Y != right.Y;
    }

    public override string ToString()
    {
        return "(" + X + ", " + Y + ")";
    }
}
