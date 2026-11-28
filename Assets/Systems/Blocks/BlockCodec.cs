using System;
using System.Collections.Generic;
using System.Linq;
using DuszaTake3.ViewModels;
using Minescript;

namespace DuszaTake3.Blocks
{
    public static class BlockCodec
    {
        private const int IndentSize = 2;

        private readonly record struct Frame(int Indent, BlockSlot Slot);

        public static BlockSlot Parse(string[] lines) {
            var root = new BlockSlot("Program", null);
            var stack = new List<Frame>();

            foreach (string line in lines) {
                string trimmed = line.Trim();
                if (trimmed.Length == 0) continue;

                int indent = 0;
                foreach (char c in line) {
                    if (c != ' ') break;
                    indent++;
                }

                while (stack.Count > 0 && stack[^1].Indent >= indent) stack.RemoveAt(stack.Count - 1);

                BlockSlot target = stack.Count == 0 ? root : stack[^1].Slot;
                string[] tokens = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (tokens.Length == 0) continue;

                if (tokens[0] == "return") {
                    BlockNode? owner = target.Owner;

                    while (owner != null && owner is not FunctionBlock) owner = owner.ParentSlot?.Owner;
                    if (owner is FunctionBlock function) function.Return = ParseExpr(tokens, 1);

                    continue;
                }

                if (tokens[0] == "else") {
                    if (target.Items.Count > 0 && target.Items[^1] is IfBlock ifBlock) {
                        ifBlock.HasElse = true;
                        stack.Add(new Frame(indent, ifBlock.Else));
                    }

                    continue;
                }

                BlockNode node = CreateNode(tokens);
                target.Append(node);
                if (node.IsControl) stack.Add(new Frame(indent, node.Slots[0]));
            }

            Normalize(root);
            return root;
        }

        private static void Normalize(BlockSlot root) {
            var functions = new List<BlockNode>();
            CollectFunctions(root, functions);

            int index = 0;
            foreach (BlockNode function in functions) {
                function.ParentSlot = root;
                root.Items.Insert(index++, function);
            }
        }

        private static void CollectFunctions(BlockSlot slot, List<BlockNode> functions) {
            foreach (BlockNode node in slot.Items.ToList()) {
                if (node.Kind == BlockKind.Function) {
                    slot.Items.Remove(node);
                    functions.Add(node);
                }

                foreach (BlockSlot child in node.Slots) CollectFunctions(child, functions);
            }
        }

        private static BlockNode CreateNode(string[] t) {
            switch (t[0]) {
                case "step": return new StepBlock(ParseExpr(t, 2));
                case "turn": return new TurnBlock(ParseExpr(t, 2));
                case "mine": return new MineBlock();
                case "print": return new PrintBlock(ParseExpr(t, 1));
                case "set": return new SetBlock(t.Length > 1 ? t[1] : "", IsCallValue(t) ? ParseCall(t) : ParseExpr(t, 3));
                case "if": return new IfBlock(ParseExpr(t, 1));
                case "change": return new ChangeBatteryBlock();
                case "drill": return new DrillBlock(t.Length > 2 ? t[2] : "1");
                case "place": return new PlaceBlock();
                case "add": return new ListAddBlock(t.Length > 1 ? t[1] : "", t.Length > 3 ? t[3] : "");
                case "remove": return new ListRemoveBlock(t.Length > 1 ? t[1] : "", t.Length > 3 ? t[3] : "");
                case "removeAt": return new ListRemoveAtBlock(t.Length > 1 ? t[1] : "", t.Length > 3 ? t[3] : "");
                case "insert": return new ListInsertBlock(t.Length > 1 ? t[1] : "", t.Length > 3 ? t[3] : "", t.Length > 5 ? t[5] : "");
                case "replace": return new ListReplaceBlock(t.Length > 1 ? t[1] : "", t.Length > 3 ? t[3] : "", t.Length > 5 ? t[5] : "");
                case "func": return new FunctionBlock(t.Length > 1 ? t[1] : "", t.Skip(2).ToArray());
                case "call": return new CallBlock(t.Length > 1 ? t[1] : "", t.Skip(2).ToArray());
                default: return new WhileBlock(ParseExpr(t, 1));
            }
        }

        private static bool IsCallValue(string[] t) =>
            t.Length > 4 && t[3] == "call" && !BlockRules.Operators.Contains(t[4]);

        private static ValueExpr ParseCall(string[] t) {
            var expr = new ValueExpr();
            expr.SetCall(new CallBlock(t[4], t.Skip(5).ToArray()));
            return expr;
        }

        private static ValueExpr ParseExpr(string[] t, int start) {
            try {
                return ValueExpr.FromTokens(t, start);
            } catch (MineScriptError e) {
                EditorPageViewModel.editorPageViewModelInstance?.PushLogMessage(e.ErrorCode.ToString(), ConsoleLogType.Error);
                return ValueExpr.Raw(start < t.Length ? string.Join(" ", t, start, t.Length - start) : "");
            }
        }

        public static List<CodeLine> Write(BlockSlot program) {
            var lines = new List<CodeLine>();
            WriteSlot(program, 0, lines);
            return lines;
        }

        public static string[] ToText(BlockSlot program) {
            List<CodeLine> lines = Write(program);
            var text = new string[lines.Count];

            for (int i = 0; i < lines.Count; i++) text[i] = lines[i].Text;

            return text;
        }

        private static void WriteSlot(BlockSlot slot, int level, List<CodeLine> lines) {
            string pad = new string(' ', level * IndentSize);

            foreach (BlockNode node in slot.Items) {
                lines.Add(new CodeLine(lines.Count + 1, pad + node.Header, node));

                foreach (BlockSlot child in node.Slots) {
                    if (child.Name == "Else") lines.Add(new CodeLine(lines.Count + 1, pad + "else", node));
                    WriteSlot(child, level + 1, lines);
                }

                if (node is FunctionBlock function && HasReturn(function))
                    lines.Add(new CodeLine(lines.Count + 1, pad + new string(' ', IndentSize) + "return " + function.Return.ToText(), node));
            }
        }

        private static bool HasReturn(FunctionBlock function) =>
            function.Return.Kind != ValueKind.Simple || function.Return.Leaf.Text.Length > 0;
    }
}
