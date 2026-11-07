namespace Minescript;

public class Robot
{
    private Rotation _rotation;
    private Vector2 _position;
    
    public Robot(Rotation rotation, Vector2 position)
    {
        _rotation = rotation;
        _position = position;
    }
    
    public Vector2 GetPosition() => _position;
    public Rotation GetRotation() => _rotation;

    public Vector2 InFront()
    {
        return _position + RotationExtensions.RotationToVector2(_rotation);
    }
    
    public void StepForward()
    {
        _position += RotationExtensions.RotationToVector2(_rotation);
    }

    public void Rotate()
    {
        _rotation += 1;
        if ((int)_rotation == 4)
        {
            _rotation = 0;
        }
    }
}