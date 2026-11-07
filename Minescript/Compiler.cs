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
        public Robot GetRobot() => _robot;
        private string[] _keywords = new []
        {
            "+", "-", "*",                   // arithmetics
            "<", "<=", ">", ">=", "=", "!=", // comparison
            "and",  "or", "not",             // logisch
            "if", "then", "else",            // if
            "while"                          // loop
        };
        public event Action<List<List<char>>, HashSet<(int, int)>, int, Robot> OnMapChange;
        private void NotifyMapChange() => OnMapChange?.Invoke(_map.GetMap(), _map.GetExplored(), _goldMined, _robot);
        
        
        private StreamWriter _log;
        private string _cur;

        private IEnumerator<int> _run;
        private readonly HashSet<int> _breakpoints = new();
        public int CurrentLine { get; private set; } = -1;
        public bool Finished { get; private set; }
        public IReadOnlyDictionary<string, M_Object> Variables => _variables;
        public void StartRun()
        {
            _run?.Dispose();
            _log?.Close();
            _variables.Clear(); _currLines = 0; _goldMined = 0; Finished = false; ManualMode = false;

            _map = new Map((string[])_mapLines.Clone(), _width, _height);
            var pos = _map.GetRobotPosition();
            _robot = new Robot(_map.GetRobotRotation(), pos);
            _map.MarkExplored(pos);
            
            _log = new StreamWriter(_outputPath);
            _run = ExecuteBlock(0, _lines.Length).GetEnumerator();
            NotifyMapChange();
        }
        
        private string[] _mapLines;
        private int _height, _width;

        public void Load()
        {
            using var sr = new StreamReader(_inputPath);
            string currLine;
            
            var first = sr.ReadLine().Split(' ');
            _height = int.Parse(first[0]);
            _width  = int.Parse(first[1]);

            _mapLines = new string[_height];
            for (int i = 0; i < _height; i++) _mapLines[i] = sr.ReadLine();

            var lines = new List<string>();
            while (!sr.EndOfStream) lines.Add(sr.ReadLine().Replace("\t", " "));
            _lines = lines.ToArray();
        }
        
        public int RunQuiet()
        {
            Load();
            StartRun();
            while (!Finished) Step();
            return 0;
        }

        public void Step()
        {
            if (Finished) return;
            try
            {
                if (_run.MoveNext()) { CurrentLine = _run.Current; NotifyMapChange(); return; }
                _log.WriteLine("EOR");
            }
            catch (LimitExceeded) { _log.WriteLine("INSTRUCTION_COUNT_LIMIT_EXCEEDED"); }
            catch (MineScriptError e)
            {
                _cur += " " + e.ErrorCode; EndLine(); _log.WriteLine("EOR");
            }
            Finished = true;
            _log.Close();
            NotifyMapChange();
        }
        
        public bool ManualMode { get; private set; }
        private void AbortRun()
        {
            if (!Finished)
            {
                _run?.Dispose();
                Finished = true;
                _log?.Close();
            }
            ManualMode = true;
        }

        public void ManualTurn(int n) { AbortRun(); for (int i = 0; i < n; i++) _robot.Rotate(); NotifyMapChange(); }

        public void ManualStep(int n)
        {
            AbortRun();
            for (int i = 0; i < n; i++)
            {
                var next = _robot.InFront();
                if (_map.IsInBounds(next) )
                {
                    if (_map.GetCharAt(next) != '#')
                    {
                        _robot.StepForward();
                        _map.MarkExplored(_robot.GetPosition());
                    }
                }
            }
            NotifyMapChange();
        }
        
        public void ManualMine()
        {
            AbortRun();
            if (_map.MineAt(_robot.GetPosition())) _goldMined++;
            NotifyMapChange();
        }


        public void RunToBreakpoint()
        {
            do Step(); while (!Finished && !_breakpoints.Contains(CurrentLine));
        }

        public void ToggleBreakpoint(int line)
        {
            if (!_breakpoints.Remove(line)) _breakpoints.Add(line);
        }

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
            _robot = new Robot(_map.GetRobotRotation(), robotPos);
            
            var lines = new List<string>();
            while (!sr.EndOfStream) lines.Add(sr.ReadLine().Replace("\t", " "));
            _lines = lines.ToArray();
            try
            {
                try
                {
                    ExecuteBlock(0, _lines.Length);
                    _log.WriteLine("EOR");
                }
                catch (LimitExceeded) { _log.WriteLine("INSTRUCTION_COUNT_LIMIT_EXCEEDED"); }
                catch (MineScriptError e)
                {
                    _cur += " " + e.ErrorCode;
                    EndLine();
                    _log.WriteLine("EOR");
                }
            }
            finally
            {
                sr.Close();
                _log.Close();
            }

            return 0;
        }
        
        private IEnumerable<int> ExecuteBlock(int start, int end)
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
                        yield return pc;
                        BeginLine(pc);
                        bool cond = EvalCondition(tokens[1]);
                        EndLine();
                        if (cond)
                            foreach (var x in ExecuteBlock(pc + 1, bodyEnd)) yield return x;

                        bool hasElse = bodyEnd < end
                            && GetIndentLevel(_lines[bodyEnd]) == GetIndentLevel(line)
                            && Tokenizer.Tokenize(_lines[bodyEnd])[0] == "else";
                        if (hasElse)
                        {
                            int elseEnd = FindBlockEnd(bodyEnd);
                            if (!cond)
                            {
                                yield return bodyEnd;
                                BeginLine(bodyEnd);
                                EndLine();
                                foreach (var x in ExecuteBlock(bodyEnd + 1, elseEnd)) yield return x;
                            }
                            pc = elseEnd;
                        }
                        else pc = bodyEnd;
                        break;
                    }
                    case "while":
                        while (true)
                        {
                            yield return pc;
                            BeginLine(pc);
                            bool c = EvalCondition(tokens[1]);
                            EndLine();
                            if (!c) break;
                            foreach (var x in ExecuteBlock(pc + 1, bodyEnd)) yield return x;
                        }
                        pc = bodyEnd;
                        break;
                    default:
                        yield return pc;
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
                case "step":
                    StepForward(tokens[2]);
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
            var value = Evaluate(tokens.Skip(2).ToArray());
            if (_variables.TryGetValue(tokens[0], out var old) &&
                old.GetObjectType() != value.GetObjectType())
                throw new E_TYPE_MISMATCH();
            _variables[tokens[0]] = value;
        }

        public void Print(string token)
        {
            LogAdd("print");
            var v = StringToObject(token);
            string s = v.ToString().ToLower();
            LogAdd(s);
        }
        
        private void LogAdd(string s) { _cur += " " + s; }
        
        public bool IsThere(string token)
        {
            LogAdd("isThere");
            bool result;
            var obj = StringToObject(token);
            LogAdd(obj.ToString());
            if (obj.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_ARG();
            switch ((int)obj.GetValue())
            {
                case 0: // empty
                    if (!_map.IsInBounds(_robot.InFront()))
                    {
                        LogAdd("false");
                        return false;
                    }

                    result = _map.GetCharAt(_robot.InFront()) == '.';
                    LogAdd(result.ToString().ToLower());
                    return result;
                case 1:  // wall
                    if (!_map.IsInBounds(_robot.InFront()))
                    {
                        LogAdd("true");
                        return true;
                    }

                    result = _map.GetCharAt(_robot.InFront()) == '#';
                    LogAdd(result.ToString().ToLower());
                    return result;
                case 2: // gold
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
            LogAdd("mine here");
            
            if (!_map.MineAt(_robot.GetPosition()))
            {
                throw new E_NO_GOLD();
            }
            
            _goldMined++;
            _map.MarkExplored(_robot.GetPosition());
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
                
                var obj = StringToObject(tokens[index + 1]);
                if (obj.GetObjectType() !=  M_TYPES.M_NUMBER) throw new E_BAD_ARG();
                tokens.RemoveRange(index, 2);
                tokens.Insert(index, IsThere(((int)obj.GetValue()).ToString()).ToString());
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
        private M_Object Evaluate(string[] rhs)
        {
            if (rhs.Length == 1) return StringToObject(rhs[0]);
            if (rhs[0] == "isThere") return new M_Object(IsThere(rhs[1]));
        
            if (rhs[0] == "not")
            {
                var v = StringToObject(rhs[1]);
                if (v.GetObjectType() != M_TYPES.M_BOOLEAN_LIT) throw new E_BAD_OPERAND();
                return new M_Object(!(bool)v.GetValue());
            }
        
            string op = rhs[1];
            bool isEq   = op == "=" || op == "<>";
            bool wantInt = op is "+" or "-" or "*" or "<" or "<=" or ">" or ">=";
            var want = wantInt ? M_TYPES.M_NUMBER : M_TYPES.M_BOOLEAN_LIT;
        
            var l = StringToObject(rhs[0]);
            if (!isEq && l.GetObjectType() != want) throw new E_BAD_OPERAND();  // before reading r
            var r = StringToObject(rhs[2]);
            if (l.GetObjectType() != r.GetObjectType()) throw new E_BAD_OPERAND();
        
            if (wantInt)
            {
                int a = (int)l.GetValue(), b = (int)r.GetValue();
                return op switch
                {
                    "+" => new M_Object(a + b),
                    "-" => new M_Object(a - b),
                    "*" => new M_Object(a * b),
                    "<" => new M_Object(a < b),
                    "<=" => new M_Object(a <= b),
                    ">" => new M_Object(a > b),
                    _ => new M_Object(a >= b),
                };
            }
            if (isEq)
            {
                bool same = l.GetValue().Equals(r.GetValue());
                return new M_Object(op == "=" ? same : !same);
            }
            bool x = (bool)l.GetValue(), y = (bool)r.GetValue();
            return new M_Object(op == "and" ? x && y : x || y);
        }
    }
}
