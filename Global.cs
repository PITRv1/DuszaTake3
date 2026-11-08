using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using DuszaTake3.ViewModels;
using Minescript;

static class Global 
{
    public static Window? Window;
    public static string[] CodeData {private set; get;} = {};
    public static List<List<char>> MapData {private set; get;} = new();
    public static Compiler? compilerInstance {private set; get;}
    public static string globalOutputPath = "";

    public static void LoadStartData(string inputPath, string outputPath)
    {   
        if (!File.Exists(inputPath))
        {
            Console.WriteLine("Incorrect input file path: "+inputPath);
            return;
        }

        globalOutputPath = outputPath; 

        string[] inputData = File.ReadAllLines(inputPath);

        int linesUntilCode = int.Parse(inputData[0].Split(" ")[0]);

        List<string> mapData = new();
        List<string> codeData = new();

        compilerInstance = new(inputPath, outputPath);
        compilerInstance.Load();
        compilerInstance.StartRun();

        for (int i = 0; i < inputData.Length; i++)
        {
            if (i > linesUntilCode) codeData.Add(inputData[i]);
            else mapData.Add(inputData[i]);
        }

        CodeData = codeData.ToArray();
        ReadInitialMap(mapData);

        Console.WriteLine("Loaded input file: "+inputPath);

        MainViewModel.ChangeToEditor();
    }

    private static void ReadInitialMap(List<string> inputData)
    {
        string[] mapDimensions = inputData[0].Split(" ");
        int mapX = Convert.ToInt32(mapDimensions[1]);
        int mapY = Convert.ToInt32(mapDimensions[0]);

        for(int i = 1; i < mapY + 1; i++)
        {
            List<char> line = [];
            for(int j = 0; j < mapX; j++)
            {
                line.Add(inputData[i][j]);
            }   

            MapData.Add(line);
        }
    }
}