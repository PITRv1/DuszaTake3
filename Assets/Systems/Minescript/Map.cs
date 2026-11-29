using System;
using System.Collections.Generic;
using System.Linq;

namespace MineScript;

public class Map
{
    private List<List<char>> _map = new();
    private Vector2 _size;
    private Vector2 _robotPosition;
    private Rotation _robotRotation;
    private HashSet<(int, int)> _placedSupports = new();
    private HashSet<(int, int)> _explored = new();

    public char GetCharAt(int x, int y)
    {
        return _map[y][x];
    }

    public bool IsSupport(int x, int y)
    {
        return _placedSupports.Contains((x, y));
    }

    public bool IsWall(int x, int y)
    {
        if (!IsInBounds(new Vector2(x, y)))
            return false;

        return _map[y][x] == '#' ||
               _map[y][x] == '$' ||
               _map[y][x] == '%';
    }

    private int CountEmptyNeighbours(Vector2 position)
    {
        var empty = 8;
        for (var i = 0; i < 3; i++)
        {
            if (IsWall(position.X - 1 + i, position.Y - 1) || IsSupport(position.X - 1 + i, position.Y - 1)) empty--;
            if (IsWall(position.X - 1 + i, position.Y + 1) || IsSupport(position.X - 1 + i, position.Y + 1)) empty--;
        }

        if (IsWall(position.X - 1, position.Y) || IsSupport(position.X - 1, position.Y)) empty--;
        if (IsWall(position.X + 1, position.Y) || IsSupport(position.X + 1, position.Y)) empty--;

        return empty;
    }

    public WallType GetWallTypeAt(Vector2 position)
    {
        if (!IsInBounds(position))
            return WallType.NonMineableWall;
        return _map[position.Y][position.X] switch
        {
            '#' => WallType.NonMineableWall,
            '$' => WallType.GoldWall,
            '%' => WallType.MineableWall,
            _ => WallType.NonWall
        };
    }

    public void Drill(Vector2 position)
    {
        if (!IsWall(position.X, position.Y))
        {
            throw new NoWallError();
        }
        if ((GetCharAt(position.X, position.Y) == '%' || GetCharAt(position.X, position.Y) == '$') && CountEmptyNeighbours(position) >= 6)
        {
            throw new CaveInError();
        }
        _map[position.Y][position.X] = _map[position.Y][position.X] == '%' ?  '.' : '@';
    }

    public void PlaceSupport(Vector2 position)
    {
        var coordinate = (position.X, position.Y);
        if (!_placedSupports.Contains(coordinate))
        {
            _placedSupports.Add(coordinate);
            return;
        }
        throw new SupportAlreadyExistsError();
    }

    public void MarkExplored(Vector2 position)
    {
        if (IsInBounds(position)) _explored.Add((position.Y, position.X));
    }

    public List<List<char>> GetMap() => _map.ToList();
    public HashSet<(int, int)> GetExplored() => _explored.ToHashSet();

    public bool IsExplored(Vector2 position) => _explored.Contains((position.X, position.Y));

    public char GetCharAt(Vector2 position)
    {
        return _map[position.Y][position.X];
    }

    public bool MineAt(Vector2 position)
    {
        if (_map[position.Y][position.X] == '@')
        {
            _map[position.Y][position.X] = '.';
            return true;
        }
        return false;
    }

    public bool IsInBounds(Vector2 position)
    {
        return position.X >= 0 && position.Y >= 0 && position.X < _size.X && position.Y < _size.Y;
    }

    public bool IsPositionValid(Vector2 position)
    {
        if (_map[position.Y][position.X] == '#' || IsInBounds(position)) return false;
        return true;
    }

    public Map(string[] map, int width, int height)
    {
        _map = map.Select(row => row.ToList()).ToList();
        _size = new Vector2(width, height);

        _robotPosition = FindRobotPosition();
        _robotRotation = ReadRobotRotation(_robotPosition);
        _map[_robotPosition.Y][_robotPosition.X] = '.';
    }

    // public Rotation GetRobotRotation()
    // {
    //
    // }

    public Vector2 GetReverseFacingVector(Vector2 position)
    {
        return _map[position.Y][position.X] switch
        {
            '>' => new Vector2(-1, 0),
            'v' => new Vector2(0, 1),
            '<' => new Vector2(1, 0),
            '^' => new Vector2(0, -1)
        };
    }

    public Rotation ReadRobotRotation(Vector2 position)
    {
        return _map[position.Y][position.X] switch
        {
            '>' => Rotation.Right,
            'v' => Rotation.Down,
            '<' => Rotation.Left,
            '^' => Rotation.Up
        };
    }

    public Rotation GetRobotRotation() => _robotRotation;

    private Vector2 FindRobotPosition()
    {
        for (int i = 0; i < _size.Y; i++)
        {
            for (int j = 0; j < _size.X; j++)
            {
                if (_map[i][j] == '>' || _map[i][j] == 'v' || _map[i][j] == '<' || _map[i][j] == '^')
                {
                    return new Vector2(j, i);
                }
            }
        }
        throw new Exception("Invalid robot position");
    }

    public Vector2 GetRobotPosition() => _robotPosition;
}
