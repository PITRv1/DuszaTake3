using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualBasic;

namespace Minescript
{
    public class Compiler
    {
        
        private string _inputPath;
        private string _outputPath;
        private const int MAX_LINES = 1000;
        private int _currLines = 0;
        private Robot _robot;
        private Map _map;
        private int _goldMined = 0;
        private Dictionary<string, M_Object> _variables = new Dictionary<string, M_Object>();
        private bool _skipIndent = true;
        private int _indentLevel = 0;
        private bool _lastIf = false;
        private bool _inIf = false;
        
        private string[] _keywords = new []
        {
            "+", "-", "*",                   // arithmetics
            "<", "<=", ">", ">=", "=", "!=", // comparison
            "and",  "or", "not",             // logisch
            "if", "then", "else",            // if
            "while"                          // loop
        };
        private StreamWriter _log;
        private string _cur;

        private class LimitExceeded : Exception { }

        private void BeginLine(int pc)
        {
            if (_currLines >= MAX_LINES) throw new LimitExceeded();
            _currLines++;
            _cur = (pc + 1).ToString();
        }
        private void EndLine() { _log.WriteLine(_cur); }
        public Compiler(string inputPath, string outputPath)
        {
            _inputPath = inputPath;
            _outputPath = outputPath;
        }
        private string[] _lines;
        public int Compile()
        {
            var sr = new StreamReader(_inputPath);
            _log = new StreamWriter(_outputPath);

            var firstLine = sr.ReadLine().Split(' ');
            var height = int.Parse(firstLine[0]);
            var width = int.Parse(firstLine[1]);
            List<string> map = new List<string>();
            for (int i = 0; i < height; i++)
            {
                map.Add(sr.ReadLine());
            }
            
            _map = new Map(map.ToArray(), width, height);
            var robotPos = _map.GetRobotPosition();
            _robot = new Robot(_map.GetRobotRotation(robotPos), robotPos);
            
            var lines = new List<string>();
            while (!sr.EndOfStream) lines.Add(sr.ReadLine().Replace("\t", " "));
            _lines = lines.ToArray();
            Console.WriteLine("aura");
            try
            {
                ExecuteBlock(0, _lines.Length);
                _log.WriteLine("EOR");
            }
            catch (LimitExceeded)
            {
                _log.WriteLine("INSTRUCTION_COUNT_LIMIT_EXCEEDED");
            }
            catch (MineScriptError e)
            {
                _cur += " " + e.ErrorCode;
                EndLine();
                _log.WriteLine("EOR");
            }

            sr.Close();
            _log.Close();
            return 0;
        }
        
        private void ExecuteBlock(int start, int end)
        {
            int pc = start;
            while (pc < end)
            {
                var line = _lines[pc];
                var tokens = Tokenizer.Tokenize(line);
                int bodyEnd = FindBlockEnd(pc);

                switch (tokens[0])
                {
                    case "if":
                    {
                        BeginLine(pc);
                        bool cond = EvalCondition(tokens[1]);
                        Console.WriteLine($"Condition: {cond}");
                        EndLine();
                        if (cond) ExecuteBlock(pc + 1, bodyEnd);

                        bool hasElse = bodyEnd < end
                            && GetIndentLevel(_lines[bodyEnd]) == GetIndentLevel(line)
                            && Tokenizer.Tokenize(_lines[bodyEnd])[0] == "else";
                        if (hasElse)
                        {
                            int elseEnd = FindBlockEnd(bodyEnd);
                            if (!cond)
                            {
                                BeginLine(bodyEnd);
                                EndLine();
                                ExecuteBlock(bodyEnd + 1, elseEnd);
                            }
                            pc = elseEnd;
                        }
                        else pc = bodyEnd;
                        break;
                    }
                    case "while":
                        while (true)
                        {
                            BeginLine(pc);
                            bool c = EvalCondition(tokens[1]);
                            EndLine();
                            if (!c) break;
                            ExecuteBlock(pc + 1, bodyEnd);
                        }
                        pc = bodyEnd;
                        break;
                    default:
                        BeginLine(pc);
                        CompileLine(tokens);
                        EndLine();
                        pc++;
                        break;
                }
            }
        }

        private bool EvalCondition(string token)
        {
            var o = StringToObject(token); 
            if (o.GetObjectType() != M_TYPES.M_BOOLEAN_LIT) throw new E_NON_BOOL_CONDITION(); 
            return (bool)o.GetValue();
        }

        public void CompileLine(string[] tokens)
        {
            switch (tokens[0])
            {
                case "set":
                    Set(tokens.Skip(1).ToArray());
                    break;
                case "print":
                    Print(tokens[1]);
                    break;
                case "turn":
                    TurnBy(tokens[2]);
                    break;
                case "mine":
                    MineHere();
                    break;
            }
        }

        private int FindBlockEnd(int header)
        {
            int indent = GetIndentLevel(_lines[header]);
            int i = header + 1;
            while (i < _lines.Length &&
                   (string.IsNullOrWhiteSpace(_lines[i]) || GetIndentLevel(_lines[i]) > indent))
                i++;
            return i;
        }

        public int GetIndentLevel(string line)
        {
            int level = 0;
            foreach (var c in line)
            {
                if (c == ' ') level++;
                else break;
            }

            return level;
        }

        public void Set(string[] tokens)
        {
            string name = tokens[0];
            var after_to = tokens.Skip(2).ToList();
            string value = after_to.Count == 1 ? after_to[0] : ComputeExpression(after_to);
            if (_variables.ContainsKey(name))
            {
                var new_type = M_TYPES_CONVERTER.STRING_TO_MTYPES(value);
                if (_variables[name].GetObjectType() != new_type)
                {
                    throw new E_TYPE_MISMATCH();
                }
            }
            _variables[name] = M_Object.STRING_TO_OBJECT(value);
        }

        public void Print(string token)
        {
            LogAdd("print");
            var v = StringToObject(token);
            string s = v.ToString().ToLower();
            LogAdd(s);
            Console.WriteLine(s);
        }
        
        private void LogAdd(string s) { _cur += " " + s; }
        
        public bool IsThere(int val)
        {
            LogAdd("isThere");
            bool result;
            LogAdd(val.ToString());
            switch (val)
            {
                case 0:
                    if (!_map.IsInBounds(_robot.InFront()))
                    {
                        LogAdd("false");
                        return false;
                    }

                    result = _map.GetCharAt(_robot.InFront()) == '.';
                    LogAdd(result.ToString().ToLower());
                    return result;
                case 1:
                    if (!_map.IsInBounds(_robot.InFront()))
                    {
                        LogAdd("true");
                        return true;
                    }

                    result = _map.GetCharAt(_robot.InFront()) == '#';
                    LogAdd(result.ToString().ToLower());
                    return result;
                case 2:
                    if (!_map.IsInBounds(_robot.InFront()))
                    {
                        LogAdd("false");
                        return false;
                    }

                    result = _map.GetCharAt(_robot.InFront()) == '@';
                    LogAdd(result.ToString().ToLower());
                    return result;
                default:
                    throw new E_BAD_ARG();
            }
        }

        public void StepForward(string token)
        {
            LogAdd("step forward");
            var n = StringToObject(token);
            LogAdd(n.ToString());
            if (n.GetObjectType() == M_TYPES.M_BOOLEAN_LIT) throw new E_BAD_ARG();

            for (int i = 0; i < (int)n.GetValue(); i++)
            {
                var next = _robot.InFront();
                if (!_map.IsInBounds(next) || _map.GetCharAt(next) == '#')
                    throw new E_BEDROCK_HIT();
                _robot.StepForward();
                _map.MarkExplored(_robot.GetPosition());
            }
        }

        private M_Object StringToObject(string str)
        {
            if (_variables.TryGetValue(str, out var obj)) return obj;
            if (bool.TryParse(str, out bool b)) return new M_Object(b);
            if (int.TryParse(str, out int i)) return new M_Object(i);
            throw new E_UNINITIALIZED();
        }

        public void MineHere()
        {
            if (!_map.MineAt(_robot.GetPosition()))
            {
                throw new E_NO_GOLD();
            }
        }

        public void TurnBy(string token)
        {
            LogAdd("turn by");
            var obj = StringToObject(token);
            LogAdd(obj.ToString());
            if (obj.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_ARG();
            for (int i = 0; i < (int)obj.GetValue(); i++)
            {
                _robot.Rotate();
            }
        }

        public string ComputeExpression(List<string> tokens)
        {
            while (tokens.IndexOf("not") != -1)
            {
                var index = tokens.IndexOf("not");
                var b = StringToObject(tokens[index + 1]);
                string value = (!b).ToString().ToLower();
                tokens.RemoveRange(index, 2);
                tokens.Insert(index, value);
            }

            while (tokens.IndexOf("isThere") != -1)
            {
                var index = tokens.IndexOf("isThere");
                var value = tokens[index + 1];
                tokens.RemoveRange(index, 2);
                tokens.Insert(index, IsThere(int.Parse(value)).ToString());
            }
            
            while (tokens.IndexOf("*") != -1)
            {
                var index = tokens.IndexOf("*");
                if (index == 0 || index == tokens.Count - 1)
                {
                    throw new E_BAD_OPERAND();
                }
                var l = StringToObject(tokens[index - 1]);
                var r = StringToObject(tokens[index + 1]);
                
                var value = (l * r).ToString();
                tokens.RemoveRange(index - 1, 3);
                tokens.Insert(index - 1, value);
            }
            
            while (tokens.IndexOf("+") != -1 ||  tokens.IndexOf("-") != -1)
            {
                var indexOfPlus = tokens.IndexOf("+");
                var indexOfMinus = tokens.IndexOf("-");
                
                var index = new List<int> { indexOfMinus, indexOfPlus }.Where(i => i != -1).Order().Take(1).ToList()[0];
                var operand = tokens[index];
                if (index == 0 || index == tokens.Count - 1)
                {
                    throw new E_BAD_OPERAND();
                }

                var l = StringToObject(tokens[index - 1]);
                var r = StringToObject(tokens[index + 1]);
                var value = operand == "+" ? (l + r).ToString() : (l - r).ToString();
                tokens.RemoveRange(index - 1, 3);
                tokens.Insert(index - 1, value);
            }

            while (tokens.IndexOf("=")  != -1  || tokens.IndexOf("<>") != -1 || 
                   tokens.IndexOf("<")  != -1 || tokens.IndexOf(">")  != -1  ||
                   tokens.IndexOf("<=") != -1 || tokens.IndexOf(">=") != -1    )

            {
                var equals = tokens.IndexOf("=");
                var notEquals = tokens.IndexOf("<>");
                var less = tokens.IndexOf("<");
                var more = tokens.IndexOf(">");
                var lessEq = tokens.IndexOf("<=");
                var moreEq = tokens.IndexOf(">=");

                var index = new List<int> { equals, notEquals, less, more, lessEq, moreEq }.Where(i => i != -1).Order().Take(1).ToList()[0];
                var operand = tokens[index];

                var l = StringToObject(tokens[index - 1]);
                var r = StringToObject(tokens[index + 1]);
                
                switch (operand)
                {
                    case "=":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l == r).ToString());
                        break;
                    case "<>":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l != r).ToString());
                        break;
                    case "<":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l < r).ToString());
                        break;
                    case ">":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l > r).ToString());
                        break;
                    case "<=":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l <= r).ToString());
                        break;
                    case ">=":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l >= r).ToString());
                        break;
                } 
            }

            while (tokens.IndexOf("and") != -1)
            {
                var index = tokens.IndexOf("and");
                var l = StringToObject(tokens[index - 1]);
                var r = StringToObject(tokens[index + 1]);
                
                string value = (l && r).ToString();
                tokens.RemoveRange(index - 1, 3);
                tokens.Insert(index - 1, value);
            }

            while (tokens.IndexOf("or") != -1)
            {
                var index = tokens.IndexOf("or");
                var l = StringToObject(tokens[index - 1]);
                var r = StringToObject(tokens[index + 1]);
                
                string value = (l || r).ToString();
                tokens.RemoveRange(index - 1, 3);
                tokens.Insert(index - 1, value);
            }

            return tokens[0].ToLower();
        }
    }
}
