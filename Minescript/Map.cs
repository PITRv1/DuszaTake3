using System;
using System.Collections.Generic;
using System.Linq;

namespace Minescript;

public class Map
{
    private List<List<char>> _map = new();
    private Vector2 _size;
    private Vector2 _robotPos;
    private Rotation _robotRot;

    public char GetCharAt(int x, int y)
    {
        return _map[y][x];
    }
    
    private HashSet<(int, int)> _explored = new HashSet<(int, int)>();

    public void MarkExplored(Vector2 pos)
    {
        if (IsInBounds(pos)) _explored.Add((pos.y, pos.x));
    }

    public List<List<char>> GetMap() => _map.ToList();
    public HashSet<(int, int)> GetExplored() => _explored.ToHashSet();

    public bool IsExplored(Vector2 pos) => _explored.Contains((pos.x, pos.y));
    
    public char GetCharAt(Vector2 position)
    {
        return _map[position.y][position.x];
    }

    public bool MineAt(Vector2 position)
    {
        if (_map[position.y][position.x] == '@')
        {
            _map[position.y][position.x] = '.';
            return true;
        }
        return false;
    }

    public bool IsInBounds(Vector2 position)
    {
        return position.x >= 0 && position.y >= 0 && position.x < _size.x && position.y < _size.y;
    }

    public bool ValidPosition(Vector2 position)
    {
        if (_map[position.y][position.x] == '#' || IsInBounds(position)) return false;
        return true;
    }

    public Map(string[] map, int width, int height)
    {
        _map = map.Select(x => x.ToList()).ToList();
        _size = new Vector2(width, height);
        
        _robotPos = InitGetRobotPosition();
        _robotRot = InitGetRobotRotation(_robotPos);
        _map[_robotPos.y][_robotPos.x] = '.';
        
    }

    // public Rotation GetRobotRotation()
    // {
    //     
    // }
    
    public Vector2 GetRobotRotationVector(Vector2 position)
    {
        return _map[position.y][position.x] switch
        {
            '>' => new Vector2(-1, 0),
            'v' => new Vector2(0, 1),
            '<' => new Vector2(1, 0),
            '^' => new Vector2(0, -1)
        };
    }
    
    public Rotation InitGetRobotRotation(Vector2 position)
    {
        return _map[position.y][position.x] switch
        {
            '>' => Rotation.RIGHT,
            'v' => Rotation.DOWN,
            '<' => Rotation.LEFT,
            '^' => Rotation.UP
        };
    }
    
    public Rotation GetRobotRotation() => _robotRot;

    private Vector2 InitGetRobotPosition()
    {
        for (int i = 0; i < _size.y; i++)
        {
            for (int j = 0; j < _size.x; j++)
            {
                if (_map[i][j] != '.' && _map[i][j] != '#' && _map[i][j] != '@')
                {
                    return new Vector2(j, i);
                }
            }
        }
        throw new Exception("Invalid robot position");
    }
    
    public Vector2 GetRobotPosition() => _robotPos;
}