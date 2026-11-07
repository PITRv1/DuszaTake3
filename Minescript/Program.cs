using System;

namespace Minescript
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Hello World!");
            Compiler c = new Compiler("input.txt", "output.txt");
            c.Compile();
        }
    }
}
