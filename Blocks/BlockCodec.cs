using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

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
                string[] tokens = trimmed.Split(' ');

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

            return root;
        }

        private static BlockNode CreateNode(string[] t) {
            switch (t[0]) {
                case "step": return new StepBlock(t[2]);
                case "turn": return new TurnBlock(t[2]);
                case "mine": return new MineBlock();
                case "print": return new PrintBlock(t[1]);
                case "set": return new SetBlock(t[1], ValueExpr.FromTokens(t, 3));
                case "if": return new IfBlock(t[1]);
                case "change" when t.Length > 1 && t[1] == "battery": return new ChangeBatteryBlock();
                case "change": return new ChangeBlock(t[1]);
                case "drill": return new DrillBlock();
                case "place": return new PlaceBlock();
                default: return new WhileBlock(t[1]);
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
            }
        }
    }
}
