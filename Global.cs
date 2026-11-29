using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Minescript;

static class Global
{
    public static Window? Window;
    public static string[] CodeData { private set; get; } = { };
    public static List<List<char>> MapData { private set; get; } = new();
    public static Compiler? compilerInstance { private set; get; }
    public static Stats? statsInstance { private set; get; }
    public static Config? configInstance { private set; get; }
    public static PowerConfig? powerConfigInstance { private set; get; }
    public static string globalOutputPath = "";

    /// <summary>True once an input file has been loaded successfully.</summary>
    public static bool HasInput { get; private set; }

    /// <summary>True when the last load attempt failed because of broken or wrong file contents.</summary>
    public static bool LoadFailed { get; private set; }

    /// <summary>True when the loaded file defines a battery, which only the version 2 files do.</summary>
    public static bool BatteryDefined { get; private set; }

    // Pure data loading: this must not touch any UI, because the -q (quiet) mode uses it too.
    public static void LoadStartData(string inputPath, string outputPath) {
        HasInput = false;
        LoadFailed = false;

        if (!File.Exists(inputPath)) {
            Console.WriteLine("Incorrect input file path: " + inputPath);
            return;
        }

        try {
            ReadStartData(inputPath, outputPath);
            HasInput = true;
            Console.WriteLine("Loaded input file: " + inputPath);
        } catch (Exception ex) {
            // Broken or wrong data must not take the program down: the file select screen shows a
            // message instead and the user can pick another file.
            Console.WriteLine("Could not load input file: " + ex.Message);
            compilerInstance = null;
            LoadFailed = true;
        }
    }

    private static void ReadStartData(string inputPath, string outputPath) {
        globalOutputPath = outputPath;

        // A second loaded file must not keep the first one's power configuration.
        configInstance = null;
        powerConfigInstance = null;

        compilerInstance = new(inputPath, outputPath);
        compilerInstance.Load();
        statsInstance = new();

        InputFile inputFile = InputFile.Parse(inputPath);

        if (inputFile.Version == InputFileVersion.V2)
        {
            Console.WriteLine("Detected file version 2.0");

            BatteryDefined = inputFile.Batteries.Count > 0;

            powerConfigInstance = PowerConfig.FromValues(inputFile.EnergyValues);
            configInstance = new(
                [powerConfigInstance.Idle, powerConfigInstance.Movement, powerConfigInstance.Rotation, powerConfigInstance.DrillingGold, powerConfigInstance.DrillingWall, powerConfigInstance.PlaceSupport],
                inputFile.Batteries, inputFile.GoldDrillDurability, inputFile.RockDrillDurability);
        } else
        {
            // File version 1.0 (fallback): no battery and no drill capacities in the file
            BatteryDefined = false;
        }

        CodeData = inputFile.CodeLines.ToArray();
        MapData = inputFile.MapRows.Select(row => row.ToList()).ToList();

        // The robot needs its battery and drill capacities before the run starts.
        compilerInstance.Configure(
            inputFile.Batteries.Count > 0 ? inputFile.Batteries[0] : 100,
            inputFile.RockDrillDurability.Count > 0 ? inputFile.RockDrillDurability[0] : 100,
            inputFile.GoldDrillDurability.Count > 0 ? inputFile.GoldDrillDurability[0] : 100);
        compilerInstance.StartRun();
    }

    /// <summary>Drops the loaded file, so the user can pick another one from the file select page.</summary>
    public static void ResetLoad() {
        compilerInstance?.Stop();

        compilerInstance = null;
        statsInstance = null;
        configInstance = null;
        powerConfigInstance = null;
        MapData = new List<List<char>>();
        CodeData = [];
        globalOutputPath = "";
        HasInput = false;
        LoadFailed = false;
        BatteryDefined = false;
    }

    /// <summary>Keeps the saved power values, in the program and in the energy system.</summary>
    public static void SavePowerConfig(PowerConfig powerConfig) {
        powerConfigInstance = powerConfig.Copy();
        configInstance?.Apply(powerConfig);
    }

    /// <summary>The predefined configuration a v1 file can be started with.</summary>
    public static void UseDefaultPowerConfig() {
        powerConfigInstance = PowerConfig.CreateDefault();
        configInstance?.Apply(powerConfigInstance);
    }

}