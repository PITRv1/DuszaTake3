using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace MineScript
{
    public enum InputFileVersion
    {
        V1,
        V2
    }

    public sealed class InputFile
    {
        public const int MapMinimum = 1;
        public const int MapMaximum = 15;
        public const int MaximumBatteries = 8;
        public const int BatterySizeMinimum = 1;
        public const int BatterySizeMaximum = 100000;
        public const int DrillDurabilityMinimum = 1;
        public const int DrillDurabilityMaximum = PowerConfig.InputMaximum;
        public const int DefaultBatterySize = 2000;
        public const int DefaultRockDrillDurability = 100;
        public const int DefaultGoldDrillDurability = 20;

        public InputFileVersion Version { get; set; }
        public List<int> EnergyCosts { get; } = new();
        public List<int> Batteries { get; } = new();
        public List<int> RockDrillDurability { get; } = new();
        public List<int> GoldDrillDurability { get; } = new();
        public int Height { get; set; }
        public int Width { get; set; }
        public List<string> MapRows { get; } = new();
        public List<string> CodeLines { get; } = new();

        public static InputFileVersion VersionForPath(string path) =>
            string.Equals(Path.GetExtension(path), ".upm2", StringComparison.OrdinalIgnoreCase)
                ? InputFileVersion.V2
                : InputFileVersion.V1;

        public static InputFile Parse(string path) =>
            ParseLines(File.ReadAllLines(path), VersionForPath(path));

        public static InputFile ParseText(string text, InputFileVersion version) =>
            ParseLines(text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'), version);

        private static InputFile ParseLines(IReadOnlyList<string> lines, InputFileVersion version)
        {
            var file = new InputFile { Version = version };
            int headerLines;

            if (version == InputFileVersion.V2)
            {
                if (lines.Count < 5) throw new FormatException("The file is too short for a version 2 file.");

                file.EnergyCosts.AddRange(ParseInts(lines[0]));
                file.Batteries.AddRange(ParseInts(lines[1]));
                file.RockDrillDurability.AddRange(ParseInts(lines[2]));
                file.GoldDrillDurability.AddRange(ParseInts(lines[3]));
                ReadDimensions(lines[4], out int height, out int width);
                file.Height = height;
                file.Width = width;
                headerLines = 5;

                ValidateEnergyCosts(file.EnergyCosts);
                ValidateBatteries(file.Batteries);
                ValidateDrillDurability(file.RockDrillDurability);
                ValidateDrillDurability(file.GoldDrillDurability);
            }
            else
            {
                if (lines.Count < 2) throw new FormatException("The file is too short for a version 1 file.");

                ReadDimensions(lines[0], out int height, out int width);
                file.Height = height;
                file.Width = width;
                headerLines = 1;
            }

            if (file.Height < MapMinimum || file.Height > MapMaximum ||
                file.Width < MapMinimum || file.Width > MapMaximum)
                throw new FormatException("The map size is outside the supported range.");

            if (lines.Count < headerLines + file.Height)
                throw new FormatException("The file does not contain every map row.");

            for (int i = 0; i < file.Height; i++)
            {
                string row = lines[headerLines + i] ?? "";
                if (row.Length < file.Width) row = row.PadRight(file.Width, '.');
                if (row.Length > file.Width) row = row[..file.Width];
                file.MapRows.Add(row);
            }

            for (int i = headerLines + file.Height; i < lines.Count; i++)
                file.CodeLines.Add(lines[i]);

            while (file.CodeLines.Count > 0 && string.IsNullOrWhiteSpace(file.CodeLines[^1]))
                file.CodeLines.RemoveAt(file.CodeLines.Count - 1);

            return file;
        }

        private static void ReadDimensions(string line, out int height, out int width)
        {
            string[] parts = (line ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2 ||
                !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out height) ||
                !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out width))
                throw new FormatException("The map size is missing or not a number.");
        }

        private static void ValidateEnergyCosts(List<int> values)
        {
            if (values.Any(value => value < 0 || value > PowerConfig.InputMaximum))
                throw new FormatException("An energy cost is outside the supported range.");
        }

        private static void ValidateBatteries(List<int> values)
        {
            if (values.Count == 0)
                throw new FormatException("The file does not define a battery.");
            if (values.Any(value => value < BatterySizeMinimum || value > BatterySizeMaximum))
                throw new FormatException("A battery size is outside the supported range.");
        }

        private static void ValidateDrillDurability(List<int> values)
        {
            if (values.Count == 0)
                throw new FormatException("The file does not define a drill durability.");
            if (values.Any(value => value < DrillDurabilityMinimum || value > DrillDurabilityMaximum))
                throw new FormatException("A drill durability is outside the supported range.");
        }

        private static List<int> ParseInts(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return new List<int>();

            return line.Replace(" ", "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(value => int.Parse(value, CultureInfo.InvariantCulture))
                .ToList();
        }

        public static InputFile CreateEmpty(int width = 15, int height = 15)
        {
            var file = new InputFile
            {
                Version = InputFileVersion.V2,
                Height = height,
                Width = width
            };

            file.EnergyCosts.AddRange(PowerConfig.CreateDefault().ToValues());
            file.Batteries.Add(DefaultBatterySize);
            file.RockDrillDurability.Add(DefaultRockDrillDurability);
            file.GoldDrillDurability.Add(DefaultGoldDrillDurability);

            for (int row = 0; row < height; row++)
            {
                char[] cells = Enumerable.Repeat('.', width).ToArray();
                if (row == 0 && width > 0) cells[0] = '>';
                file.MapRows.Add(new string(cells));
            }

            return file;
        }

        public string Serialize()
        {
            var text = new StringBuilder();

            if (Version == InputFileVersion.V2)
            {
                text.AppendLine(string.Join(", ", EnergyCosts));
                text.AppendLine(string.Join(", ", Batteries));
                text.AppendLine(string.Join(", ", RockDrillDurability));
                text.AppendLine(string.Join(", ", GoldDrillDurability));
            }

            text.AppendLine(Height.ToString(CultureInfo.InvariantCulture) + " " + Width.ToString(CultureInfo.InvariantCulture));

            foreach (string row in MapRows) text.AppendLine(row);
            foreach (string line in CodeLines) text.AppendLine(line);

            return text.ToString();
        }
    }
}
