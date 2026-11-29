using System;
using System.Collections.Generic;

namespace Minescript;

public class PowerConfig : IEquatable<PowerConfig>
{
    public const int SliderMaximum = 20;
    public const int InputMaximum = 999999;

    public int Idle { get; set; }
    public int Movement { get; set; }
    public int Rotation { get; set; }
    public int Mining { get; set; }
    public int DrillingGold { get; set; }
    public int DrillingWall { get; set; }
    public int PlaceSupport { get; set; }

    public PowerConfig() { }

    public PowerConfig(int idle, int movement, int rotation, int mining, int drillingGold, int drillingWall, int placeSupport)
    {
        Idle = idle;
        Movement = movement;
        Rotation = rotation;
        Mining = mining;
        DrillingGold = drillingGold;
        DrillingWall = drillingWall;
        PlaceSupport = placeSupport;
    }

    // The predefined configuration a v1 file starts from, because it has none of its own.
    public static PowerConfig CreateDefault() => new PowerConfig(1, 3, 3, 2, 4, 1, 2);

    // The v2 header stores the values in this order; a value the file does not hold keeps its default.
    public static PowerConfig FromValues(IReadOnlyList<int> values)
    {
        PowerConfig config = CreateDefault();

        if (values.Count > 0) config.Idle = values[0];
        if (values.Count > 1) config.Movement = values[1];
        if (values.Count > 2) config.Rotation = values[2];
        if (values.Count > 3) config.Mining = values[3];
        if (values.Count > 4) config.DrillingGold = values[4];
        if (values.Count > 5) config.DrillingWall = values[5];
        if (values.Count > 6) config.PlaceSupport = values[6];

        return config;
    }

    public PowerConfig Copy() =>
        new(Idle, Movement, Rotation, Mining, DrillingGold, DrillingWall, PlaceSupport);

    public bool Equals(PowerConfig? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Idle == other.Idle
            && Movement == other.Movement
            && Rotation == other.Rotation
            && Mining == other.Mining
            && DrillingGold == other.DrillingGold
            && DrillingWall == other.DrillingWall
            && PlaceSupport == other.PlaceSupport;
    }

    public override bool Equals(object? obj) => Equals(obj as PowerConfig);

    public override int GetHashCode() =>
        HashCode.Combine(Idle, Movement, Rotation, Mining, DrillingGold, DrillingWall, PlaceSupport);
}
