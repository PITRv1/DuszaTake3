using System;
using System.Collections.Generic;
using System.Text;

namespace Minescript
{
    public static class Tokenizer
    {
        //public static string[][] Tokenize(string path)
        //{
        //    return File.ReadAllLines(path).Select(l => l.Split(' ')).ToArray();
        //}

        public static string[] Tokenize(string line)
        {
            return line.Trim().Split(' ');
        }
    }
}
