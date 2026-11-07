using System;

class BasicProgramVersion
{
    public static void Run(string[] args)
    {
        Global.LoadStartData(args[1], args[2]);
        Global.compilerInstance?.RunQuiet();
    }
}