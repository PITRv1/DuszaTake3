using System;
using Minescript;

namespace DuszaTake3.Blocks
{
    public static class BlockRules
    {
        public const int MaxDepth = 3;
        public const int MaxExpressionDepth = 4;

        public static string[] Operators { get; } = ExprText.BinaryOperators;
        public static string[] UnaryOperators { get; } = { "not", "isThere", "getStat" };

        private static readonly string[] Keywords =
        {
        "and", "by", "else", "false", "forward", "here", "if", "isThere", "mine",
        "not", "or", "pick", "print", "random", "set", "step", "to", "true", "turn", "while"
    };

        public static bool IsKeyword(string text) {
            foreach (string keyword in Keywords) {
                if (string.Equals(keyword, text, StringComparison.OrdinalIgnoreCase)) return true;
            }

            return false;
        }

        private static bool IsLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        public static bool IsValidIdent(string text) {
            if (text.Length == 0 || !IsLetter(text[0]) || IsKeyword(text)) return false;

            foreach (char c in text) {
                if (!IsLetter(c) && !IsDigit(c)) return false;
            }

            return true;
        }

        public static bool IsValidOperand(string text) {
            if (text == "true" || text == "false") return true;

            bool allDigits = text.Length > 0;
            foreach (char c in text) {
                if (!IsDigit(c)) {
                    allDigits = false;
                    break;
                }
            }

            if (allDigits) return text.Length <= 3 && int.Parse(text) <= 100;
            return IsValidIdent(text);
        }

        public static bool IsValidDrill(string text) {
            return int.TryParse(text, out int id) && Enum.IsDefined(typeof(DRILL_TYPES), id);
        }

        public static bool CanInsert(BlockSlot target, BlockNode node) => CanInsert(target, node, target.Items.Count);

        public static bool CanInsert(BlockSlot target, BlockNode node, int index) {
            if (target.ArgumentsOnly) return node.Kind == BlockKind.Argument;
            if (node.Kind == BlockKind.Expression || node.Kind == BlockKind.Argument) return false;
            if (node.Kind == BlockKind.Function && target.Owner != null) return false;

            BlockNode? owner = target.Owner;

            while (owner != null) {
                if (owner == node) return false;
                owner = owner.ParentSlot?.Owner;
            }

            if (target.Depth() + node.Height() > MaxDepth) return false;

            int functions = 0;

            foreach (BlockNode item in target.Items) {
                if (item == node) continue;
                if (item.Kind != BlockKind.Function) break;
                functions++;
            }

            if (node.Kind == BlockKind.Function) return index <= functions;
            return index >= functions;
        }
    }
}
