using System;
using System.Collections.Generic;

namespace Minescript
{
    public abstract class ExprNode
    {
        public abstract int Depth { get; }
        public abstract int Precedence { get; }
    }

    public sealed class LiteralExpr : ExprNode
    {
        public string Text { get; }

        public LiteralExpr(string text)
        {
            Text = text;
        }

        public override int Depth => 0;
        public override int Precedence => ExprText.LeafPrecedence;
    }

    public sealed class UnaryExpr : ExprNode
    {
        public string Operator { get; }
        public ExprNode Operand { get; }

        public UnaryExpr(string op, ExprNode operand)
        {
            Operator = op;
            Operand = operand;
        }

        public override int Depth => 1 + Operand.Depth;
        public override int Precedence => ExprText.UnaryPrecedence;
    }

    public sealed class BinaryExpr : ExprNode
    {
        public string Operator { get; }
        public ExprNode Left { get; }
        public ExprNode Right { get; }

        public BinaryExpr(string op, ExprNode left, ExprNode right)
        {
            Operator = op;
            Left = left;
            Right = right;
        }

        public override int Depth => 1 + Math.Max(Left.Depth, Right.Depth);
        public override int Precedence => ExprText.Precedence(Operator);
    }

    public static class ExprText
    {
        public const int OrPrecedence = 1;
        public const int AndPrecedence = 2;
        public const int ComparisonPrecedence = 3;
        public const int AddPrecedence = 4;
        public const int MultiplyPrecedence = 5;
        public const int UnaryPrecedence = 6;
        public const int LeafPrecedence = 7;

        public static string[] BinaryOperators { get; } = { "+", "-", "*", "=", "<>", "<", "<=", ">", ">=", "and", "or" };

        public static int Precedence(string op) => op switch
        {
            "or" => OrPrecedence,
            "and" => AndPrecedence,
            "=" or "<>" or "<" or "<=" or ">" or ">=" => ComparisonPrecedence,
            "+" or "-" => AddPrecedence,
            "*" => MultiplyPrecedence,
            _ => LeafPrecedence
        };

        public static string Write(ExprNode node) => node switch
        {
            LiteralExpr literal => literal.Text,
            UnaryExpr unary => unary.Operator + " " + Wrap(unary.Operand, UnaryPrecedence, false),
            BinaryExpr binary => Wrap(binary.Left, binary.Precedence, false) + " " + binary.Operator + " " + Wrap(binary.Right, binary.Precedence, true),
            _ => node.ToString() ?? ""
        };

        private static string Wrap(ExprNode child, int parentPrecedence, bool right) {
            string text = Write(child);
            int childPrecedence = child.Precedence;
            bool needsParentheses = childPrecedence < parentPrecedence || (right && childPrecedence == parentPrecedence);

            return needsParentheses ? "( " + text + " )" : text;
        }
    }

    public static class ExprParser
    {
        public static ExprNode Parse(IReadOnlyList<string> tokens, int start, int maxDepth = int.MaxValue) {
            if (start >= tokens.Count) return new LiteralExpr("");

            var cursor = new Cursor(tokens, start);
            ExprNode node = ParseOr(cursor);

            if (!cursor.AtEnd) throw new E_BAD_OPERAND();
            if (node.Depth > maxDepth) throw new E_BAD_INPUT();

            return node;
        }

        private static ExprNode ParseOr(Cursor cursor) {
            ExprNode left = ParseAnd(cursor);

            while (cursor.Match("or")) left = new BinaryExpr("or", left, ParseAnd(cursor));

            return left;
        }

        private static ExprNode ParseAnd(Cursor cursor) {
            ExprNode left = ParseComparison(cursor);

            while (cursor.Match("and")) left = new BinaryExpr("and", left, ParseComparison(cursor));

            return left;
        }

        private static ExprNode ParseComparison(Cursor cursor) {
            ExprNode left = ParseAdditive(cursor);

            while (cursor.MatchAny("=", "<>", "<", "<=", ">", ">=")) {
                string op = cursor.Previous;
                left = new BinaryExpr(op, left, ParseAdditive(cursor));
            }

            return left;
        }

        private static ExprNode ParseAdditive(Cursor cursor) {
            ExprNode left = ParseMultiplicative(cursor);

            while (cursor.MatchAny("+", "-")) {
                string op = cursor.Previous;
                left = new BinaryExpr(op, left, ParseMultiplicative(cursor));
            }

            return left;
        }

        private static ExprNode ParseMultiplicative(Cursor cursor) {
            ExprNode left = ParseUnary(cursor);

            while (cursor.Match("*")) left = new BinaryExpr("*", left, ParseUnary(cursor));

            return left;
        }

        private static ExprNode ParseUnary(Cursor cursor) {
            string op = cursor.Peek;

            if (op == "not" || op == "isThere" || op == "getStat") {
                cursor.Advance();
                return new UnaryExpr(op, ParseUnary(cursor));
            }

            return ParsePrimary(cursor);
        }

        private static ExprNode ParsePrimary(Cursor cursor) {
            if (cursor.AtEnd) throw new E_BAD_OPERAND();

            if (cursor.Match("(")) {
                ExprNode node = ParseOr(cursor);
                if (!cursor.Match(")")) throw new E_BAD_OPERAND();
                return node;
            }

            string token = cursor.Next();
            if (token == ")") throw new E_BAD_OPERAND();

            return new LiteralExpr(token);
        }

        private sealed class Cursor
        {
            private readonly IReadOnlyList<string> _tokens;
            private int _index;

            public Cursor(IReadOnlyList<string> tokens, int start) {
                _tokens = tokens;
                _index = start;
            }

            public bool AtEnd => _index >= _tokens.Count;
            public string Peek => AtEnd ? "" : _tokens[_index];
            public string Previous => _tokens[_index - 1];

            public string Next() {
                if (AtEnd) throw new E_BAD_OPERAND();
                return _tokens[_index++];
            }

            public void Advance() {
                if (AtEnd) throw new E_BAD_OPERAND();
                _index++;
            }

            public bool Match(string token) {
                if (AtEnd || _tokens[_index] != token) return false;
                _index++;
                return true;
            }

            public bool MatchAny(params string[] tokens) {
                if (AtEnd) return false;

                foreach (string token in tokens) {
                    if (_tokens[_index] == token) {
                        _index++;
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
