using System;

namespace MineScript;

public static class StepTesting
{
    public static void TestStep()
    {
        Console.WriteLine("Step: 0");
        var key = Console.ReadKey();
        var line = 0;
        Global.compilerInstance?.Load();
        Global.compilerInstance?.StartRun();
        while (key.Key != ConsoleKey.Escape)
        {
            Global.compilerInstance?.Step();
            Console.WriteLine($"Step: {++line}");
            foreach (var name in Global.compilerInstance.Variables.Keys)
            {
                var obj = Global.compilerInstance.Variables[name];
                Console.WriteLine($"{name}: {obj.ToString()} : {obj.GetValueType().ToString()}");
            }
            key = Console.ReadKey();
        }
    }
}