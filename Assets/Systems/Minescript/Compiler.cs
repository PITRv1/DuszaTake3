using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Avalonia.Xaml.Interactions.Custom;
using DuszaTake3.ViewModels;

namespace MineScript
{
    public class Compiler // even tho it's an interpreter but bruh
    {
        public event Action<List<List<char>>, HashSet<(int, int)>, int, Robot, Dictionary<string, MObject>> OnMapChange;
        private void NotifyMapChange()
        {
            RecordStats();
            OnMapChange?.Invoke(_map.GetMap(), _map.GetExplored(), _goldMined, _robot, _variables);
        }

        private record FuncDef(string[] Params, int BodyStart, int BodyEnd);
        
        private readonly Dictionary<string, FuncDef> _funcs = new();
        private readonly Stack<Dictionary<string, MObject>> _frames = new();
        private int _mainStart;
        private bool _returning;
        private MObject _returnValue;
        
        private static readonly HashSet<string> BinOps = new() { "+", "-", "*", "=", "<>", "<", "<=", ">", ">=", "and", "or" };

        private void ParseFunctions()
        {
            _funcs.Clear();
            int i = 0;
            while (i < _lines.Length)
            {
                if (string.IsNullOrWhiteSpace(_lines[i])) { i++; continue; }
                var t = Tokenizer.Tokenize(_lines[i]);
                if (t[0] != "func") break;
                int end = FindBlockEnd(i);
                _funcs[t[1]] = new FuncDef(t.Skip(2).ToArray(), i + 1, end);
                i = end;
            }

            _mainStart = i;
        }

        private static bool IsCallExpr(string[] t) =>
            t.Length >= 5 && t[0] == "set" && t[3] == "call" && !BinOps.Contains(t[4]);

        public sealed record SyntaxIssue(int Line, string Message);

        private static readonly HashSet<string> ReservedWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "+", "-", "*", "/", "<", "<=", ">", ">=", "=", "<>", "!=",
            "and", "or", "not", "if", "then", "else", "while",
            "set", "to", "print", "step", "forward", "turn", "by",
            "mine", "here", "place", "drill", "change", "battery",
            "add", "remove", "removeAt", "insert", "replace", "from", "at", "in", "with",
            "call", "func", "function", "return", "contains", "item", "of", "length",
            "pick", "random", "isThere", "getStat", "checkWall", "true", "false", "list"
        };

        public static bool IsKeyword(string text) => ReservedWords.Contains(text);

        public static bool IsValidIdentifier(string text)
        {
            if (string.IsNullOrEmpty(text) || !IsAsciiLetter(text[0]) || IsKeyword(text)) return false;

            foreach (char c in text)
                if (!IsAsciiLetter(c) && (c < '0' || c > '9')) return false;

            return true;
        }

        private static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

        public static SyntaxIssue? ValidateSyntax(IReadOnlyList<string> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                string line = (lines[i] ?? "").Replace('\t', ' ');
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] tokens = Tokenizer.Tokenize(line).Where(token => token.Length > 0).ToArray();
                if (tokens.Length == 0) continue;

                try
                {
                    string? error = ValidateStatement(tokens);
                    if (error != null) return new SyntaxIssue(i + 1, error);
                }
                catch (MineScriptError e)
                {
                    string message = e.ErrorCode switch
                    {
                        MineScriptErrorCode.E_BAD_OPERAND => "Invalid expression.",
                        MineScriptErrorCode.E_BAD_ARG => "Invalid argument.",
                        MineScriptErrorCode.E_UNINITIALIZED => "Unknown value.",
                        _ => e.ErrorCode.ToString()
                    };

                    return new SyntaxIssue(i + 1, message);
                }
            }

            return null;
        }

        private static string? ValidateStatement(string[] t)
        {
            switch (t[0])
            {
                case "step":
                case "turn":
                    if (t.Length < 3) return t[0] + " needs a keyword and a value.";
                    return ValidateExpression(t, 2);
                case "print":
                    if (t.Length < 2) return "print needs a value.";
                    return ValidateExpression(t, 1);
                case "set":
                    if (t.Length < 4) return "set needs a variable name and a value.";
                    if (t[2] != "to") return "set expects 'to' before the value.";

                    string? target = ValidateIdentifier(t[1], "variable name");
                    if (target != null) return target;
                    if (t[3] != "call") return ValidateExpression(t, 3);
                    if (t.Length < 5) return "A call needs a function name.";
                    return ValidateIdentifier(t[4], "function name") ?? ValidateArguments(t, 5);
                case "if":
                case "while":
                    if (t.Length < 2) return t[0] + " needs a condition.";
                    return ValidateExpression(t, 1);
                case "mine":
                case "place":
                case "else":
                case "change":
                    return null;
                case "return":
                    return t.Length > 1 ? ValidateExpression(t, 1) : null;
                case "drill":
                    if (t.Length < 3 || (t[2] != "1" && t[2] != "2"))
                        return "drill expects 1 or 2 after 'drill forward'.";
                    return null;
                case "func":
                    if (t.Length < 2) return "A function needs a name.";

                    string? functionName = ValidateIdentifier(t[1], "function name");
                    if (functionName != null) return functionName;
                    return ValidateIdentifiers(t, 2, "argument name");
                case "call":
                    if (t.Length < 2) return "A call needs a function name.";
                    return ValidateIdentifier(t[1], "function name") ?? ValidateArguments(t, 2);
                case "add":
                case "remove":
                    if (t.Length < 4) return t[0] + " needs a value and a list.";
                    return ValidateLiteral(t[1]) ?? ValidateIdentifier(t[3], "list name");
                case "removeAt":
                    if (t.Length < 4) return "removeAt needs an index and a list.";
                    return (t[1] == "all" ? null : ValidateLiteral(t[1])) ?? ValidateIdentifier(t[3], "list name");
                case "insert":
                    if (t.Length < 6) return "insert needs a value, an index and a list.";
                    return ValidateLiteral(t[1]) ?? ValidateLiteral(t[3]) ?? ValidateIdentifier(t[5], "list name");
                case "replace":
                    if (t.Length < 6) return "replace needs an index, a list and a value.";
                    return ValidateLiteral(t[1]) ?? ValidateIdentifier(t[3], "list name") ?? ValidateLiteral(t[5]);
                default:
                    return "Unknown statement '" + t[0] + "'.";
            }
        }

        private static string? ValidateExpression(string[] tokens, int start)
        {
            return ValidateNode(ExprParser.Parse(tokens, start));
        }

        private static string? ValidateNode(ExprNode node)
        {
            switch (node)
            {
                case LiteralExpr literal:
                    return ValidateLiteral(literal.Text);
                case UnaryExpr unary:
                    return ValidateNode(unary.Operand);
                case BinaryExpr binary:
                    return ValidateNode(binary.Left) ?? ValidateNode(binary.Right);
                case ListItemExpr item:
                    return ValidateNode(item.Index) ?? ValidateNode(item.List);
                case ListLengthExpr length:
                    return ValidateNode(length.Operand);
                case ListContainsExpr contains:
                    return ValidateNode(contains.List) ?? ValidateNode(contains.Item);
                case PickRandomExpr pick:
                    return ValidateNode(pick.From) ?? ValidateNode(pick.To);
                default:
                    return null;
            }
        }

        private static string? ValidateLiteral(string text)
        {
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) return null;
            if (text is "true" or "false" or "list" or "[]") return null;
            if (IsValidIdentifier(text)) return null;

            return "Invalid value '" + text + "'.";
        }

        private static string? ValidateIdentifier(string text, string role)
        {
            return IsValidIdentifier(text) ? null : "Invalid " + role + " '" + text + "'.";
        }

        private static string? ValidateIdentifiers(string[] tokens, int start, string role)
        {
            for (int i = start; i < tokens.Length; i++)
            {
                string? error = ValidateIdentifier(tokens[i], role);
                if (error != null) return error;
            }

            return null;
        }

        private static string? ValidateArguments(string[] tokens, int start)
        {
            for (int i = start; i < tokens.Length; i++)
            {
                string? error = ValidateLiteral(tokens[i]);
                if (error != null) return error;
            }

            return null;
        }

        private void RecordStats()
        {
            if (Global.statsInstance == null || _robot == null) return;

            double battery = _batteryMax <= 0 ? 0 : System.Math.Max(0, _robot.GetBatteryLevel()) * 100.0 / _batteryMax;
            double wall = _robot.GetRockDrill()?.RemainingPercent ?? 0;
            double gold = _robot.GetGoldDrill()?.RemainingPercent ?? 0;

            Global.statsInstance.RecordSample(battery, wall, gold);
        }

        /// <summary>A manual control was rejected; the view shows this as a warning popup.</summary>
        public event Action<string>? OnManualError;
        public event Action? OnCaveIn;

        private void ReportManualError(MineScriptError e)
        {
            string code = e.ErrorCode.ToString();
            EditorPageViewModel.editorPageViewModelInstance?.PushLogMessage(code, ConsoleLogType.Error);
            OnManualError?.Invoke(code);
        }
        
        private int _goldMined = 0;
        private int _executedLines = 0;
        private const int MaxExecutedLines = 1000;
        private string _inputPath;
        private string _outputPath;
        private string _logLine;
        
        private IEnumerator<int> _run;
        private string[] _lines;
        private StreamWriter _log;
        
        private Map _map;
        private string[] _mapLines;
        private int _height, _width;
        private Robot _robot;
        
        private readonly List<string> _logLines = new();
        private readonly HashSet<int> _breakpoints = new();
        private Dictionary<string, MObject> _variables = new Dictionary<string, MObject>();
        private List<string> _objectNames = new List<string>();
        
        public IReadOnlyList<string> LogLines => _logLines;
        public Robot GetRobot() => _robot;

        /// <summary>The current map, so the view can read supports and tiles without a second event.</summary>
        public Map GetMap() => _map;
        private readonly HashSet<string> _keywords = new () // for the next stage of the comp if we actually go through
        {
            "+", "-", "*",                   // arithmetics
            "<", "<=", ">", ">=", "=", "!=", // comparison
            "and",  "or", "not",             // logisch
            "if", "then", "else",            // if
            "while"                          // loop
        };

        private readonly HashSet<string> _specialObjects = new()
        {
            "list", 
        };
        
        public HashSet<string> Keywords => _keywords;
        
        
        public bool ManualMode { get; private set; }
        public int CurrentLine { get; private set; } = -1;
        public bool Finished { get; private set; }
        public string LastError { get; private set; }
        public IReadOnlyDictionary<string, MObject> Variables => _variables;

        private int _batteryMax = 100;
        private int _rockDrillMax = 100;
        private int _goldDrillMax = 100;

        /// <summary>Robot capacities from the input file header (energy, battery, rock drill, gold drill).</summary>
        public void Configure(int battery, int rockDrill, int goldDrill)
        {
            _batteryMax = battery > 0 ? battery : 100;
            _rockDrillMax = rockDrill > 0 ? rockDrill : 100;
            _goldDrillMax = goldDrill > 0 ? goldDrill : 100;
        }

        public void StartRun()
        {
            LastError = null;
            _logLines?.Clear();
            _run?.Dispose();
            _log?.Close();
            _frames.Clear();
            _variables = new Dictionary<string, MObject>();
            _frames.Push(_variables);
            _returning = false;
            _returnValue = null;
            ParseFunctions();
            _executedLines = 0; _goldMined = 0; Finished = false; ManualMode = false;
            Global.statsInstance?.ResetHistory();

            _map = new Map((string[])_mapLines.Clone(), _width, _height);
            var pos = _map.GetRobotPosition();
            _robot = new Robot(_map.GetRobotRotation(), pos, new GoldDrill(_goldDrillMax), new RockDrill(_rockDrillMax), Global.configInstance != null ? Global.configInstance.Batteries : new List<int>(_batteryMax));
            _map.MarkExplored(pos);
            
            _log = new StreamWriter(_outputPath);
            _log.AutoFlush = true;
            _log.NewLine = "\n";
            _run = ExecuteBlock(_mainStart, _lines.Length).GetEnumerator();
            NotifyMapChange();
        }

        public void ResetRun()
        {
            EditorPageViewModel.editorPageViewModelInstance?.Editor.ClearMarks();
            Global.statsInstance?.Reset();
            StartRun();
        }

        private (FuncDef f, Dictionary<string, MObject> frame) PrepareCall(string[] t, int nameIndex)
        {
            if (!_funcs.TryGetValue(t[nameIndex], out FuncDef f)) 
                throw new UndefinedFunctionError();
            var args = t.Skip(nameIndex + 1).ToArray();
            if (args.Length != f.Params.Length)
                throw new WrongArgumentCountError();
            
            var frame = new Dictionary<string, MObject>();
            for (int i = 0; i < f.Params.Length; i++)
            {
                frame[f.Params[i]] = StringToObject(args[i]);
            }

            return (f, frame);
        }

        private IEnumerable<int> RunCall((FuncDef f, Dictionary<string, MObject> frame) c)
        {
            _frames.Push(c.frame);
            _variables = c.frame;
            foreach (var x in ExecuteBlock(c.f.BodyStart, c.f.BodyEnd)) yield return x;
            _returning = false;
            _frames.Pop();
            _variables = _frames.Peek();
        }

        private void StoreResult(string name)
        {
            if (_returnValue is null) throw new NoReturnValueError();
            var value = _returnValue;
            _returnValue = null;
            if (_variables.TryGetValue(name, out var old) && old.GetValueType() != value.GetValueType())
                throw new TypeMismatchError();
            _variables[name] = value;
        }
        

        public void Load()
        {
            using var sr = new StreamReader(_inputPath);

            // Version 2 files start with four header lines (energy, battery, rock drill, gold drill).
            if (Path.GetExtension(_inputPath) == ".upm2")
                for (int i = 0; i < 4; i++) sr.ReadLine();

            var first = sr.ReadLine().Split(' ');
            _height = int.Parse(first[0]);
            _width  = int.Parse(first[1]);

            _mapLines = new string[_height];
            for (int i = 0; i < _height; i++) _mapLines[i] = sr.ReadLine();

            var lines = new List<string>();
            while (!sr.EndOfStream) lines.Add(sr.ReadLine().Replace("\t", " "));
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1])) lines.RemoveAt(lines.Count - 1);
            _lines = lines.ToArray();
        }

        public void LoadLines(List<string> data)
        {
            _lines = data.ToArray();
        }
        
        public int RunQuiet()
        {
            try
            {
                Load();
                StartRun();
                while (!Finished) Step();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            finally { _log?.Close(); }
            return 0;
        }

        /// <summary>Ends the current run early; used when the loaded file is dropped.</summary>
        public void Stop()
        {
            _run?.Dispose();
            Finished = true;
            CurrentLine = -1;
            _log?.Close();
        }

        public void Step()
        {
            if (Finished) return;
            try
            {
                if (_run.MoveNext()) CurrentLine = _run.Current;
                else { WriteLog("EOR"); Finish(); }
            }
            catch (LimitExceeded)
            {
                LastError = "INSTRUCTION_COUNT_LIMIT_EXCEEDED";
                WriteLog(LastError); Finish();
            }
            catch (MineScriptError e)
            {
                LastError = e.ErrorCode.ToString();
                _logLine += " " + LastError; EndLine(); WriteLog("EOR"); Finish();
                if (e.ErrorCode == MineScriptErrorCode.E_CAVE_IN) OnCaveIn?.Invoke();
            }
            catch (Exception ex)                     // a bug: don't invent log lines
            {
                Console.WriteLine(ex);
                LastError = "INTERNAL: " + ex.Message; Finish();
            }
            NotifyMapChange();                       // outside the try
        }
        
        private void AbortRun()
        {
            if (!Finished)
            {
                _run?.Dispose();
                Finished = true;
                CurrentLine = -1;
                _log?.Close();
            }
            ManualMode = true;
        }

        public void ManualTurn(int n)
        {
            AbortRun();
            try
            {
                for (int i = 0; i < n; i++) _robot.Rotate();
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }

        public void ManualStep(int n)
        {
            AbortRun();
            try
            {
                for (int i = 0; i < n; i++)
                {
                    var next = _robot.InFront();
                    if (_map.IsInBounds(next) )
                    {
                        if (!_map.IsWall(next.X, next.Y))
                        {
                            _robot.StepForward();
                            _map.MarkExplored(_robot.GetPosition());
                        }
                    }
                }
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }
        
        public void ManualIsThere(string token)
        {
            AbortRun();
            try
            {
                EditorPageViewModel.editorPageViewModelInstance?.PushLogMessage(IsThere(token).ToString(), ConsoleLogType.Config);
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }

        public void ManualCheckWall()
        {
            AbortRun();
            if (_robot == null || _map == null) return;

            try
            {
                EditorPageViewModel.editorPageViewModelInstance?.PushLogMessage(CheckWall().ToString(), ConsoleLogType.Config);
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }
        
        public void ManualMine()
        {
            AbortRun();
            if (_robot == null || _map == null) return;

            try
            {
                MineHereAction();
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }

        public void ManualDrill(DrillType drill)
        {
            AbortRun();
            if (_robot == null || _map == null) return;

            var target = _robot.InFront();
            try
            {
                if (!_map.IsInBounds(target)) throw new NoWallError();
                _robot.Drill(_map.GetWallTypeAt(target), drill);
                _map.Drill(target);
                _map.MarkExplored(target);
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }

        // public void ManualChangeDrill(int drill)
        // {
        //     AbortRun();
        //     if (_robot == null) return;
        //     try
        //     {
        //         _robot.ChangeDrill(drill == 0 ? 0 : 1);
        //     }
        //     catch (MineScriptError e)
        //     {
        //         ReportManualError(e);
        //     }
        //     NotifyMapChange();
        // }

        public void ManualPlaceSupport()
        {
            AbortRun();
            if (_robot == null || _map == null) return;
            var position = _robot.GetPosition();
            try
            {
                if (_map.IsSupport(position.X, position.Y)) throw new SupportAlreadyExistsError();
                _robot.PlaceSupport();
                _map.PlaceSupport(position);
            }
            catch (MineScriptError e)
            {
                ReportManualError(e);
            }
            NotifyMapChange();
        }

        public void ManualChangeBattery()
        {
            AbortRun();
            if (_robot == null) return;
            _robot.ResetBattery();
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

        private static bool IsIdleExempt(string[] t) =>
            t[0] == "step"   ||
            t[0] == "turn"   ||
            t[0] == "mine"   ||
            t[0] == "drill"  ||
            t[0] == "change" ||
            t[0] == "place";

        private void BeginLine(int pc)
        {
            if (_executedLines >= MaxExecutedLines) throw new LimitExceeded();
            _executedLines++;
            _logLine = (pc + 1).ToString();

            if (!IsIdleExempt(Tokenizer.Tokenize(_lines[pc])))
                ChargeEnergy(EnergyCost.Idle);
        }
        private void Finish() 
        { 
            Finished = true;
            CurrentLine = -1; 
            _log?.Close();
        }
        private void WriteLog(string s) { _logLines.Add(s); _log.WriteLine(s); }
        private void EndLine() => WriteLog(_logLine);
        public Compiler(string inputPath, string outputPath)
        {
            _inputPath = inputPath;
            _outputPath = outputPath;
        }

        
        private IEnumerable<int> ExecuteBlock(int start, int end)
		{
  		    int pc = start;
            while (pc < end)
            {
                var line = _lines[pc];
                if (string.IsNullOrWhiteSpace(line)) { pc++; continue; }
                var tokens = Tokenizer.Tokenize(line);
                int bodyEnd = FindBlockEnd(pc);

                switch (tokens[0])
                {
                    case "if":
                    {
                        yield return pc;
                        BeginLine(pc);
                        bool cond = EvalCondition(tokens.Skip(1).ToArray());
                        EndLine();
                        if (cond)
                        {
                            foreach (var x in ExecuteBlock(pc + 1, bodyEnd)) yield return x;
                            if (_returning) yield break;
                        }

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
                                if (_returning) yield break;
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
                            bool c = EvalCondition(tokens.Skip(1).ToArray());
                            EndLine();
                            if (!c) break;
                            foreach (var x in ExecuteBlock(pc + 1, bodyEnd)) yield return x;
                            if (_returning) yield break;
                        }
                        pc = bodyEnd;
                        break;
                    case "call":
                    {
                        yield return pc;
                        BeginLine(pc);
                        var call = PrepareCall(tokens, 1);
                        EndLine();
                        foreach (var x in RunCall(call)) yield return x;
                        _returnValue = null;
                        pc++;
                        break;
                    }

                    case "set" when IsCallExpr(tokens):
                    {
                        yield return pc;
                        BeginLine(pc);
                        var call = PrepareCall(tokens, 4);
                        EndLine();
                        foreach (var x in RunCall(call)) yield return x;

                        yield return pc;
                        BeginLine(pc);
                        StoreResult(tokens[1]);
                        EndLine();
                        pc++;
                        break;
                    }
                    case "return":
                        yield return pc;
                        BeginLine(pc);
                        _returnValue = tokens.Length > 1 ? Evaluate(tokens.Skip(1).ToArray()) : null;
                        EndLine();
                        _returning = true;
                        yield break;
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

        private bool EvalCondition(string[] tokens)
        {
            var o = Evaluate(tokens);
            if (o.GetValueType() != MType.Boolean) throw new NonBooleanConditionError();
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
                    Print(tokens.Skip(1).ToArray());
                    break;
                case "turn":
                    TurnBy(tokens.Skip(2).ToArray());
                    break;
                case "mine":
                    MineHere();
                    break;
                case "step":
                    StepForward(tokens.Skip(2).ToArray());
                    break;
                case "place":
                    Place();
                    break;
                case "drill":
                    Drill(tokens.Skip(2).ToArray());
                    break;
                case "change" when tokens.Length > 1 && tokens[1] == "battery":
                    ChangeBattery();
                    break;
                case "add":
                    Add(tokens.Skip(1).ToArray());
                    break;
                case "replace":
                    Replace(tokens.Skip(1).ToArray());
                    break;
                case "insert":
                    Insert(tokens.Skip(1).ToArray());
                    break;
                case "removeAt":
                    RemoveAt(tokens.Skip(1).ToArray());
                    break;
                case "remove":
                    Remove(tokens.Skip(1).ToArray());
                    break;
                    
            }
        }

        private bool Contains(string listName, string objName)
        {
            ListHelper(objName, listName, out var list, out var obj);
            foreach (var x in list)
            {
                if (x.GetValueType() == obj.GetValueType())
                    if (x == obj) return true;
            }
            return false;
        }
        
        private bool Contains(List<MObject> list, MObject obj)
        {
            foreach (var x in list)
            {
                if (x.GetValueType() == obj.GetValueType())
                    if (x == obj) return true;
            }
            return false;
        }

        private bool Contains(MObject listObj, MObject obj)
        {
            if (listObj.GetValueType() != MType.List) throw new BadArgumentError();
            return Contains((List<MObject>)listObj.GetValue(), obj);
        }

        private void Remove(string[] tokens)
        {
            ListHelper(tokens[0], tokens[2], out var list, out var obj);
            if (!Contains(list, obj)) throw new ListItemMissingError();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].GetValueType() == obj.GetValueType())
                {
                    if (list[i] == obj)
                    {
                        list.RemoveAt(i);
                        return;
                    }
                }
            }
        }

        private void RemoveAt(string[] tokens)
        {
            var listObj = StringToObject(tokens[2]);
            if (listObj.GetValueType() != MType.List) throw new BadArgumentError();
            var list = (List<MObject>)listObj.GetValue();
            if (tokens[0] == "all")
            {
                list.Clear();
                return;
            }
            var index = StringToObject(tokens[0]);
            if (index.GetValueType() != MType.Number) throw new BadArgumentError();
            var i = (int)index.GetValue();
            if (i < 0 || i >= list.Count) throw new OutOfRangeError();
            list.RemoveAt(i);
        }

        private int LengthOfList(string listName) => LengthOfList(StringToObject(listName));

        private int LengthOfList(MObject listObj)
        {
            if (listObj.GetValueType() != MType.List) throw new BadArgumentError();
            var list = (List<MObject>)listObj.GetValue();
            return list.Count;
        }

        private MObject GetAtList(string listName, string rawIndex) =>
            GetAtList(StringToObject(listName), StringToObject(rawIndex));

        private MObject GetAtList(MObject listObj, MObject index)
        {
            if (listObj.GetValueType() != MType.List) throw new BadArgumentError();
            var list = (List<MObject>)listObj.GetValue();
            if (index.GetValueType() != MType.Number) throw new BadArgumentError();
            var i = (int)index.GetValue();
            if (i < 0 || i >= list.Count) throw new OutOfRangeError();
            return list[i];
        }

        private void Insert(string[] tokens)
        {
            ListHelper(tokens[0], tokens[4], out var list, out var obj);
            var index = StringToObject(tokens[2]);
            if (index.GetValueType() != MType.Number) throw new BadArgumentError();
            var i = (int)index.GetValue();
            if (i < 0 || i > list.Count) throw new OutOfRangeError();
            list.Insert(i, obj);
        }

        private void ListHelper(string rawObject, string listName, out List<MObject> list, out MObject obj)
        {
            obj = StringToObject(rawObject);
            var listObj = StringToObject(listName);
            if (listObj.GetValueType() != MType.List) throw new BadArgumentError();
            list = (List<MObject>)listObj.GetValue();
        }

        private void Replace(string[] tokens)
        {
            ListHelper(tokens[4], tokens[2], out var list, out var obj);
            var index = StringToObject(tokens[0]);
            if (index.GetValueType() != MType.Number) throw new BadArgumentError();
            var i = (int)index.GetValue();
            if (i < 0 || i >= list.Count) throw new OutOfRangeError();
            list[i] = obj;
        }

        private void Add(string[] tokens)
        {
            ListHelper(tokens[0], tokens[2], out var list, out var obj);
            list.Add(obj);
        }
        
        

        // private void Make()
        // {
        //     
        // }

        private void ChangeBattery()
        {
            AppendLog("change battery");
            _robot.ResetBattery();
        }

        private void Drill(string[] tokens)
        {
            var target = _robot.InFront();
            AppendLog("drill forward");
            var obj = Evaluate(tokens);
            AppendLog(obj.ToString());
            if (obj.GetValueType() != MType.Number) throw new BadArgumentError();
            int drillId = (int)obj.GetValue();
            if (drillId != (int)DrillType.Rock && drillId != (int)DrillType.Gold) throw new BadArgumentError();
            _robot.Drill(_map.GetWallTypeAt(target), (DrillType)drillId);
            _map.Drill(target);
        }

        private void Place()
        {
            AppendLog("place support");
            var position = _robot.GetPosition();
            if (_map.IsSupport(position.X, position.Y)) throw new SupportAlreadyExistsError();
            _robot.PlaceSupport();
            _map.PlaceSupport(position);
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
            var afterTo = tokens.Skip(2).ToArray();
            var value = Evaluate(afterTo);
            if (_variables.TryGetValue(tokens[0], out var old) &&
                old.GetValueType() != value.GetValueType())
                throw new TypeMismatchError();
            _variables[tokens[0]] = value;
        }

        public void Print(string[] token)
        {
            AppendLog("print");
            var v = Evaluate(token);
            string s = v.ToString().ToLower();
            Console.WriteLine(s);
            EditorPageViewModel.editorPageViewModelInstance?.PushLogMessage(s, ConsoleLogType.Print);
            AppendLog(s);
        }
        
        private void AppendLog(string s) { _logLine += " " + s; }

        public int GetStat(string token) => GetStat(StringToObject(token));

        private int GetStat(MObject obj)
        {
            int result;
            AppendLog(obj.ToString());
            ChargeEnergy(EnergyCost.Idle);
            var pos = _robot.InFront();
            if (obj.GetValueType() != MType.Number) throw new BadArgumentError();
            switch ((int)obj.GetValue())
            {
                case 0: // batteries left
                    result = _robot.GetBatteryCount();
                    AppendLog(result.ToString().ToLower());
                    return result;
                case 1:  // current battery level
                    result = _robot.GetBatteryLevel();
                    AppendLog(result.ToString().ToLower());
                    return result;
                case 2: // wall drill durabilty
                    result = _robot.GetRockDrill().Durability;
                    AppendLog(result.ToString().ToLower());
                    return result;
                case 3: // gold wall drill durabilty
                    result = _robot.GetGoldDrill().Durability;
                    AppendLog(result.ToString().ToLower());
                    return result;
                default:
                    throw new BadArgumentError();
            }
        }

        public int CheckWall()
        {
            AppendLog("checkWall");
            ChargeEnergy(EnergyCost.Idle);
            var wall = _map.GetWallTypeAt(_robot.InFront());
            switch (wall)
            {
                case WallType.MineableWall:
                    AppendLog("0");
                    return 0;
                case  WallType.GoldWall:
                    AppendLog("1");
                    return 1;
                case WallType.NonMineableWall:
                    AppendLog("2");
                    return 2;
                default:
                    AppendLog("-1");
                    return -1;
            }
        }

        private void ChargeEnergy(EnergyCost cost)
        {
            if (Global.configInstance?.EnergyEnabled == true)
                _robot.DrainEnergy(cost);
        }
        
        public bool IsThere(string token) => IsThere(StringToObject(token));

        private bool IsThere(MObject obj)
        {
            bool result;
            AppendLog(obj.ToString());
            ChargeEnergy(EnergyCost.Idle);
            var pos = _robot.InFront();
            if (obj.GetValueType() != MType.Number) throw new BadArgumentError();
            switch ((int)obj.GetValue())
            {
                case 0: // empty
                    if (!_map.IsInBounds(pos))
                    {
                        AppendLog("false");
                        return false;
                    }
                    _map.MarkExplored(pos);
                    result = _map.GetCharAt(_robot.InFront()) == '.';
                    AppendLog(result.ToString().ToLower());
                    return result;
                case 1:  // wall
                    if (!_map.IsInBounds(pos))
                    {
                        AppendLog("true");
                        return true;
                    }
                    _map.MarkExplored(pos);
                    result = _map.GetCharAt(_robot.InFront()) == '#';
                    AppendLog(result.ToString().ToLower());
                    return result;
                case 2: // gold
                    if (!_map.IsInBounds(pos))
                    {
                        AppendLog("false");
                        return false;
                    }
                    _map.MarkExplored(pos);
                    result = _map.GetCharAt(_robot.InFront()) == '@';
                    AppendLog(result.ToString().ToLower());
                    return result;
                default:
                    throw new BadArgumentError();
            }
        }

        public void StepForward(string[] tokens)
        {
            AppendLog("step forward");
            var n = Evaluate(tokens);
            AppendLog(n.ToString());
            if (n.GetValueType() != MType.Number) throw new BadArgumentError();
            if ((int)n.GetValue() < 0) throw new BadArgumentError();
            for (int i = 0; i < (int)n.GetValue(); i++)
            {
                var next = _robot.InFront();
                if (!_map.IsInBounds(next) || _map.IsWall(next.X, next.Y))
                    throw new BedrockHitError();
                _robot.StepForward();
                _map.MarkExplored(_robot.GetPosition());
            }
        }

        private MObject StringToObject(string str)
        {
            if (_variables.TryGetValue(str, out var obj)) return obj;
            if (bool.TryParse(str, out bool b)) return new MObject(b);
            if (int.TryParse(str, out int i)) return new MObject(i);
            if (str == "[]") return new MObject("list");
            throw new UninitializedVariableError();
        }

        public void MineHere()
        {
            AppendLog("mine here");
            MineHereAction();
        }

        private void MineHereAction()
        {
            var position = _robot.GetPosition();
            if (_map.GetCharAt(position) != '@') throw new NoGoldError();

            ChargeEnergy(EnergyCost.MineHere);
            _map.MineAt(position);
            _goldMined++;
            Global.statsInstance?.IncrementGoldMined();
            _map.MarkExplored(position);
        }

        public void TurnBy(string[] tokens)
        {
            AppendLog("turn by");
            var obj = Evaluate(tokens);
            AppendLog(obj.ToString());
            if (obj.GetValueType() != MType.Number) throw new BadArgumentError();
            if ((int)obj.GetValue() < 0) throw new BadArgumentError();
            for (int i = 0; i < (int)obj.GetValue(); i++)
            {
                _robot.Rotate();
            }
        }

        private MObject Evaluate(string[] rhs)
        {
            if (rhs.Length == 0) return StringToObject("");
            if (rhs[0] == "item" && rhs.Length == 4) return GetAtList(rhs[3], rhs[1]);
            if (rhs[0] == "length" && rhs.Length == 3) return new MObject(LengthOfList(rhs[2]));
            if (rhs.Length == 3 && rhs[1] == "contains") return new MObject(Contains(rhs[0], rhs[2]));

            return EvalNode(ExprParser.Parse(rhs, 0));
        }

        private MObject EvalNode(ExprNode node)
        {
            switch (node)
            {
                case LiteralExpr literal:
                    return _specialObjects.Contains(literal.Text) ? new MObject(literal.Text) : StringToObject(literal.Text);
                case UnaryExpr unary:
                    return EvalUnary(unary);
                case BinaryExpr binary:
                    return EvalBinary(binary);
                case ListItemExpr item:
                    return GetAtList(EvalNode(item.List), EvalNode(item.Index));
                case ListLengthExpr length:
                    return new MObject(LengthOfList(EvalNode(length.Operand)));
                case ListContainsExpr contains:
                    return new MObject(Contains(EvalNode(contains.List), EvalNode(contains.Item)));
                case CheckWallExpr:
                    return new MObject(CheckWall());
                case PickRandomExpr pick:
                    return PickRandom(EvalNode(pick.From), EvalNode(pick.To));
                default:
                    throw new BadOperandError();
            }
        }

        // Inclusive on both ends: "pick random 1 to 6" returns 1, 2, 3, 4, 5 or 6.
        private MObject PickRandom(MObject from, MObject to)
        {
            if (from.GetValueType() != MType.Number || to.GetValueType() != MType.Number) throw new BadArgumentError();

            int first = (int)from.GetValue();
            int last = (int)to.GetValue();
            if (first > last) throw new BadArgumentError();

            return new MObject(Random.Shared.Next(first, last + 1));
        }

        private MObject EvalUnary(UnaryExpr unary)
        {
            switch (unary.Operator)
            {
                case "not":
                    var v = EvalNode(unary.Operand);
                    if (v.GetValueType() != MType.Boolean) throw new BadOperandError();
                    return new MObject(!(bool)v.GetValue());
                case "isThere":
                    AppendLog("isThere");
                    return new MObject(IsThere(EvalNode(unary.Operand)));
                case "getStat":
                    AppendLog("getStat");
                    return new MObject(GetStat(EvalNode(unary.Operand)));
                default:
                    throw new BadOperandError();
            }
        }

        private MObject EvalBinary(BinaryExpr binary)
        {
            string op = binary.Operator;
            bool isEq = op == "=" || op == "<>";
            bool wantInt = op is "+" or "-" or "*" or "<" or "<=" or ">" or ">=";
            var want = wantInt ? MType.Number : MType.Boolean;

            var l = EvalNode(binary.Left);
            if (!isEq && l.GetValueType() != want) throw new BadOperandError();
            var r = EvalNode(binary.Right);
            if (l.GetValueType() != r.GetValueType()) throw new BadOperandError();

            if (wantInt)
            {
                int a = (int)l.GetValue(), b = (int)r.GetValue();
                return op switch
                {
                    "+" => new MObject(a + b),
                    "-" => new MObject(a - b),
                    "*" => new MObject(a * b),
                    "<" => new MObject(a < b),
                    "<=" => new MObject(a <= b),
                    ">" => new MObject(a > b),
                    _ => new MObject(a >= b),
                };
            }
            if (isEq)
            {
                bool same = l == r;
                return new MObject(op == "=" ? same : !same);
            }
            if (l.GetValueType() != MType.Boolean) throw new BadOperandError();
            bool x = (bool)l.GetValue(), y = (bool)r.GetValue();
            return new MObject(op == "and" ? x && y : x || y);
        }
    }
}
