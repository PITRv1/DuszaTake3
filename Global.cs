using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using DuszaTake3.ViewModels;

static class Global 
{
    public static Window? Window;
    public static string[]? inputData {private set; get;}

    

    public static void LoadInputMapData(string filePath)
    {   
        if (!File.Exists(filePath))
        {
            Console.WriteLine("Incorrect input file path: "+filePath);
            return;
        }

        Console.WriteLine("Loaded input file: "+filePath);

        inputData = File.ReadAllLines(filePath);

        MainViewModel.ChangeToEditor();
    }
}