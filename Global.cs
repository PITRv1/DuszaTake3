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

        string[] inputData = File.ReadAllLines(inputPath);
        int linesUntilCode = 0;

        List<string> mapData = new();
        List<string> codeData = new();
        List<int> energyConfig = new();
        List<int> batteryData = new();
        List<int> rockDrillData = new();
        List<int> goldDrillData = new();

        if (Path.GetExtension(inputPath) == ".upm2")
        {
            Console.WriteLine("Detected file version 2.0");

            // File version 2.0
            inputData[0].Replace(" ", "").Split(",").ToList().ForEach(x => energyConfig.Add(int.Parse(x)));
            inputData[1].Replace(" ", "").Split(",").ToList().ForEach(x => batteryData.Add(int.Parse(x)));
            inputData[2].Replace(" ", "").Split(",").ToList().ForEach(x => rockDrillData.Add(int.Parse(x)));
            inputData[3].Replace(" ", "").Split(",").ToList().ForEach(x => goldDrillData.Add(int.Parse(x)));

            // The map dimensions sit on line 4, so the map runs up to that line plus its own height.
            linesUntilCode = int.Parse(inputData[4].Split(" ")[0]) + 4;

            for (int i = 4; i < inputData.Length; i++) {
                if (i > linesUntilCode) codeData.Add(inputData[i]);
                else mapData.Add(inputData[i]);
            }

            BatteryDefined = batteryData.Count > 0;

            powerConfigInstance = PowerConfig.FromValues(energyConfig);
            configInstance = new(
                [powerConfigInstance.Idle, powerConfigInstance.Movement, powerConfigInstance.Rotation, powerConfigInstance.DrillingGold, powerConfigInstance.DrillingWall, powerConfigInstance.PlaceSupport],
                batteryData, rockDrillData, goldDrillData);
        } else
        {
            // File version 1.0 (fallback): no battery and no drill capacities in the file
            BatteryDefined = false;

            linesUntilCode = int.Parse(inputData[0].Split(" ")[0]);

            for (int i = 0; i < inputData.Length; i++) {
                if (i > linesUntilCode) codeData.Add(inputData[i]);
                else mapData.Add(inputData[i]);
            }
        }

        CodeData = codeData.ToArray();
        ReadInitialMap(mapData);

        // The robot needs its battery and drill capacities before the run starts.
        compilerInstance.Configure(
            batteryData.Count > 0 ? batteryData[0] : 100,
            rockDrillData.Count > 0 ? rockDrillData[0] : 100,
            goldDrillData.Count > 0 ? goldDrillData[0] : 100);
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

    private static void ReadInitialMap(List<string> inputData) {
        string[] mapDimensions = inputData[0].Split(" ");
        int mapX = Convert.ToInt32(mapDimensions[1]);
        int mapY = Convert.ToInt32(mapDimensions[0]);

        MapData = new List<List<char>>();   // a second loaded file must not append to the first one's map

        for (int i = 1; i < mapY + 1; i++) {
            List<char> line = [];
            for (int j = 0; j < mapX; j++) {
                line.Add(j < inputData[i].Length ? inputData[i][j] : '.');
            }

            MapData.Add(line);
        }
    }
}