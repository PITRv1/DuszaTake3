using System;
using System.Collections.Generic;

namespace MineScript;

public class PowerConfig : IEquatable<PowerConfig>
{
    public const int SliderMaximum = 20;
    public const int InputMaximum = 999999;
    public const int EntryCount = 7;

    public int Idle { get; set; }
    public int Move { get; set; }
    public int Rotate { get; set; }
    public int DrillGold { get; set; }
    public int DrillRock { get; set; }
    public int MineHere { get; set; }
    public int PlaceSupport { get; set; }

    public PowerConfig() { }

    public PowerConfig(int idle, int move, int rotate, int drillGold, int drillRock, int mineHere, int placeSupport)
    {
        Idle = idle;
        Move = move;
        Rotate = rotate;
        DrillGold = drillGold;
        DrillRock = drillRock;
        MineHere = mineHere;
        PlaceSupport = placeSupport;
    }

    // The predefined configuration a v1 file starts from, because it has none of its own.
    public static PowerConfig CreateDefault() => new PowerConfig(1, 3, 3, 4, 1, 2, 2);

    // The v2 header stores the values in this order; a value the file does not hold keeps its default.
    public static PowerConfig FromValues(IReadOnlyList<int> values)
    {
        return values.Count >= EntryCount ? FromCurrentValues(values) : FromLegacyValues(values);
    }

    private static PowerConfig FromCurrentValues(IReadOnlyList<int> values)
    {
        PowerConfig config = CreateDefault();

        config.Idle = Clamp(values[0]);
        config.Move = Clamp(values[1]);
        config.Rotate = Clamp(values[2]);
        config.DrillGold = Clamp(values[3]);
        config.DrillRock = Clamp(values[4]);
        config.MineHere = Clamp(values[5]);
        config.PlaceSupport = Clamp(values[6]);

        return config;
    }

    private static PowerConfig FromLegacyValues(IReadOnlyList<int> values)
    {
        PowerConfig config = CreateDefault();

        if (values.Count > 0) config.Idle = Clamp(values[0]);
        if (values.Count > 1) config.Move = Clamp(values[1]);
        if (values.Count > 2) config.Rotate = Clamp(values[2]);
        if (values.Count > 3) config.MineHere = Clamp(values[3]);
        if (values.Count > 4)
        {
            config.DrillGold = Clamp(values[4]);
            config.DrillRock = Clamp(values[4]);
        }

        return config;
    }

    private static int Clamp(int value) => Math.Clamp(value, 0, InputMaximum);

    public int[] ToValues() =>
        [Idle, Move, Rotate, DrillGold, DrillRock, MineHere, PlaceSupport];

    public PowerConfig Copy() =>
        new(Idle, Move, Rotate, DrillGold, DrillRock, MineHere, PlaceSupport);

    public bool Equals(PowerConfig? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Idle == other.Idle
            && Move == other.Move
            && Rotate == other.Rotate
            && DrillGold == other.DrillGold
            && DrillRock == other.DrillRock
            && MineHere == other.MineHere
            && PlaceSupport == other.PlaceSupport;
    }

    public override bool Equals(object? obj) => Equals(obj as PowerConfig);

    public override int GetHashCode() =>
        HashCode.Combine(Idle, Move, Rotate, DrillGold, DrillRock, MineHere, PlaceSupport);
}
