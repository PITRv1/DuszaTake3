using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using DuszaTake3.ViewModels;

static class Global 
{
    public static Window? Window;
    public static string[] CodeData {private set; get;} = {};
    public static List<List<string>> MapData {private set; get;} = new();
    

    public static void LoadInputData(string filePath)
    {   
        if (!File.Exists(filePath))
        {
            Console.WriteLine("Incorrect input file path: "+filePath);
            return;
        }

        Console.WriteLine("Loaded input file: "+filePath);

        string[] inputData = File.ReadAllLines(filePath);

        int linesUntilCode = int.Parse(inputData[0].Split(" ")[0]);

        List<string> mapData = new();
        List<string> codeData = new();

        for (int i = 0; i < inputData.Length; i++)
        {
            if (i > linesUntilCode) codeData.Add(inputData[i]);
            else mapData.Add(inputData[i]);
        }

        CodeData = codeData.ToArray();
        ReadInitialMap(mapData);

        MainViewModel.ChangeToEditor();
    }

    private static void ReadInitialMap(List<string> inputData)
    {
        string[] mapDimensions = inputData[0].Split(" ");
        int mapX = Convert.ToInt32(mapDimensions[0]);
        int mapY = Convert.ToInt32(mapDimensions[1]);


        for(int i = 1; i < mapY + 1; i++)
        {
            List<string> line = [];

            for(int j = 0; j < mapX; j++)
            {
                line.Add(inputData[i][j].ToString());
            }   
            MapData.Add(line);
        }
    }
}