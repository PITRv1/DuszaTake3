using System;
using System.Collections.Generic;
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
        public Compiler(string inputPath, string outputPath)
        {
            _inputPath = inputPath;
            _outputPath = outputPath;
        }
        private string[] _lines;
        public int Compile()
        {
            var sr = new StreamReader(_inputPath);
            var sw = new StreamWriter(_outputPath);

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
            while (!sr.EndOfStream) lines.Add(sr.ReadLine());
            _lines = lines.ToArray();

            try
            {
                ExecuteBlock(0, _lines.Length);
            }
            catch (E_BAD_OPERAND e)
            {
                sw.WriteLine(e.ErrorCode);
            }

            sr.Close();
            sw.Close();
            return 0;
        }
        
        private void ExecuteBlock(int start, int end)
        {
            int pc = start;
            while (pc < end)
            {
                var line = _lines[pc];
                if (string.IsNullOrWhiteSpace(line)) { pc++; continue; }

                if (++_currLines > MAX_LINES)
                    throw new E_TOO_LONG();

                var tokens = Tokenizer.Tokenize(line);
                int bodyEnd = FindBlockEnd(pc);

                switch (tokens[0])
                {
                    case "if":
                        pc = If(tokens, pc, bodyEnd, end);
                        break;
                    case "while":
                        While(tokens, pc, bodyEnd);
                        pc = bodyEnd;
                        break;
                    case "else":
                        throw new E_ELSE_WITHOUT_IF();
                    default:
                        CompileLine(tokens, line);
                        pc++;
                        break;
                }
            }
        }

        public void CompileLine(string[] tokens, string line)
        {
            switch (tokens[0])
            {
                case "set":
                    Set(tokens.Skip(1).ToArray());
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

        private bool EvalCondition(string[] tokens)
        {
            var expr = tokens.Skip(1).ToList();
            if (expr.Count > 0 && expr[^1] == "then") expr.RemoveAt(expr.Count - 1);

            if (!bool.TryParse(ComputeExpression(expr), out bool b))
                throw new E_NON_BOOL_CONDITION();
            return b;
        }

        private int If(string[] tokens, int pc, int bodyEnd, int end)
        {
            bool cond = EvalCondition(tokens);
            if (cond) ExecuteBlock(pc + 1, bodyEnd);

            bool hasElse = bodyEnd < end
                && GetIndentLevel(_lines[bodyEnd]) == GetIndentLevel(_lines[pc])
                && Tokenizer.Tokenize(_lines[bodyEnd])[0] == "else";

            if (!hasElse) return bodyEnd;

            int elseEnd = FindBlockEnd(bodyEnd);
            if (!cond) ExecuteBlock(bodyEnd + 1, elseEnd);
            return elseEnd;
        }

        private void While(string[] tokens, int pc, int bodyEnd)
        {
            while (EvalCondition(tokens))
            {
                ExecuteBlock(pc + 1, bodyEnd);
                if (++_currLines > MAX_LINES) throw new E_TOO_LONG();
            }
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

        public void Print(string var)
        {
            if (_variables.ContainsKey(var))
            {
                Console.WriteLine(_variables[var].GetValue());
            }
            else if (bool.TryParse(var, out bool b))
            {
                Console.WriteLine(b);
            }
            else if (int.TryParse(var, out int i))
            {
                Console.WriteLine(i);
            }
            else
            {
                throw new E_UNINITIALIZED();
            }
        }
        
        public bool IsThere(int val)
        {
            switch (val)
            {
                case 0:
                    if (!_map.IsInBounds(_robot.InFront())) return false;
                    return _map.GetCharAt(_robot.InFront()) == '.';
                case 1:
                    if (!_map.IsInBounds(_robot.InFront())) return true;
                    return _map.GetCharAt(_robot.InFront()) == '#';
                case 2:
                    if (!_map.IsInBounds(_robot.InFront())) return true;
                    return _map.GetCharAt(_robot.InFront()) == '@';
                default:
                    throw new E_BAD_ARG();
            }
        }

        public void StepForward(int n)
        {
            for (int i = 0; i < n; i++)
            {
                _robot.StepForward();
                if (_map.ValidPosition(_robot.GetPosition())) throw new E_BEDROCK_HIT();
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

        public void TurnBy(int n)
        {
            for (int i = 0; i < n; i++)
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
                tokens.RemoveRange(index, 2);
                tokens.Insert(index, IsThere(int.Parse(tokens[index + 1])).ToString());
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

            while (tokens.IndexOf("=")  == -1  || tokens.IndexOf("!=") == -1 || 
                   tokens.IndexOf("<")  == -1 || tokens.IndexOf(">")  == -1 ||
                   tokens.IndexOf("<=") == -1 || tokens.IndexOf(">=") == -1 ||
                   tokens.IndexOf("<>") == -1)
            {
                var equals = tokens.IndexOf("=") == -1 ? tokens.IndexOf("<>") : tokens.IndexOf("=");
                var notEquals = tokens.IndexOf("!=");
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
                    case "<>":
                        tokens.RemoveRange(index - 1, 3);
                        tokens.Insert(index - 1, (l == r).ToString());
                        break;
                    case "!=":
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
