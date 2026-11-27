using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Minescript;

namespace DuszaTake3.Blocks
{
    public partial class ValueExpr : ObservableObject
    {
        public static ValueKind[] AllKinds { get; } = { ValueKind.Simple, ValueKind.Binary, ValueKind.Not, ValueKind.IsThere, ValueKind.GetStat, ValueKind.List, ValueKind.ListItem, ValueKind.ListLength, ValueKind.ListContains };

        public int Level { get; }
        public bool CanNest => Level < BlockRules.MaxExpressionDepth && Left != null;

        public ValueExpr? Left { get; private set; }
        public ValueExpr? Right { get; private set; }
        public Operand Leaf { get; } = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Prefix))]
        [NotifyPropertyChangedFor(nameof(IsBinary))]
        [NotifyPropertyChangedFor(nameof(IsUnary))]
        [NotifyPropertyChangedFor(nameof(IsLeaf))]
        [NotifyPropertyChangedFor(nameof(Depth))]
        [NotifyPropertyChangedFor(nameof(FirstChild))]
        [NotifyPropertyChangedFor(nameof(SecondChild))]
        [NotifyPropertyChangedFor(nameof(HasPrefix))]
        [NotifyPropertyChangedFor(nameof(HasMiddle))]
        [NotifyPropertyChangedFor(nameof(Middle))]
        [NotifyPropertyChangedFor(nameof(IsListKind))]
        public partial ValueKind Kind { get; set; } = ValueKind.Simple;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Depth))]
        public partial string Operator { get; set; } = "+";

        [ObservableProperty]
        public partial bool IsCollapsed { get; set; }

        public ValueExpr(int level = 0) {
            Level = level;

            if (level < BlockRules.MaxExpressionDepth) {
                Left = new ValueExpr(level + 1);
                Right = new ValueExpr(level + 1);
            }
        }

        public bool IsBinary => Kind == ValueKind.Binary;
        public bool IsUnary => Kind == ValueKind.Not || Kind == ValueKind.IsThere || Kind == ValueKind.GetStat || Kind == ValueKind.ListLength;
        public bool IsLeaf => Kind == ValueKind.Simple;
        public bool IsList => Kind == ValueKind.List;
        public bool IsListKind => IsList || Kind == ValueKind.ListItem || Kind == ValueKind.ListLength || Kind == ValueKind.ListContains;
        public bool HasPrefix => IsUnary || IsList || Kind == ValueKind.ListItem;
        public bool HasMiddle => Kind == ValueKind.ListItem || Kind == ValueKind.ListContains;
        public string Middle => Kind == ValueKind.ListItem ? "of" : Kind == ValueKind.ListContains ? "contains" : "";
        public ValueExpr? FirstChild => IsLeaf || IsList ? null : Left;
        public ValueExpr? SecondChild => IsBinary || Kind == ValueKind.ListItem || Kind == ValueKind.ListContains ? Right : null;

        public int Depth {
            get {
                if (Kind == ValueKind.Simple || Kind == ValueKind.List) return 0;

                int left = Left?.Depth ?? 0;
                int right = IsBinary || Kind == ValueKind.ListItem || Kind == ValueKind.ListContains ? Right?.Depth ?? 0 : 0;
                return 1 + Math.Max(left, right);
            }
        }

        public string Prefix => Kind switch {
            ValueKind.Not => "not",
            ValueKind.IsThere => "isThere",
            ValueKind.GetStat => "getStat",
            ValueKind.List => "list",
            ValueKind.ListItem => "item",
            ValueKind.ListLength => "length of",
            _ => ""
        };

        partial void OnKindChanged(ValueKind value) {
            if (value != ValueKind.Simple && value != ValueKind.List && Left == null) Kind = ValueKind.Simple;
        }

        public string ToText() => ExprText.Write(ToNode());

        public ExprNode ToNode() => Kind switch {
            ValueKind.Binary => new BinaryExpr(Operator, ChildNode(Left), ChildNode(Right)),
            ValueKind.Not => new UnaryExpr("not", ChildNode(Left)),
            ValueKind.IsThere => new UnaryExpr("isThere", ChildNode(Left)),
            ValueKind.GetStat => new UnaryExpr("getStat", ChildNode(Left)),
            ValueKind.List => new LiteralExpr("list"),
            ValueKind.ListItem => new ListItemExpr(ChildNode(Left), ChildNode(Right)),
            ValueKind.ListLength => new ListLengthExpr(ChildNode(Left)),
            ValueKind.ListContains => new ListContainsExpr(ChildNode(Left), ChildNode(Right)),
            _ => new LiteralExpr(Leaf.ToToken())
        };

        private static ExprNode ChildNode(ValueExpr? child) => child?.ToNode() ?? new LiteralExpr("");

        public static ValueExpr FromNode(ExprNode node, int level = 0) {
            var expr = new ValueExpr(level);

            switch (node)
            {
                case LiteralExpr literal:
                    expr.Leaf.Text = literal.Text;
                    break;
                case UnaryExpr unary:
                    expr.Kind = unary.Operator == "not" ? ValueKind.Not
                        : unary.Operator == "isThere" ? ValueKind.IsThere
                        : ValueKind.GetStat;
                    expr.Left = FromNode(unary.Operand, level + 1);
                    break;
                case BinaryExpr binary:
                    expr.Operator = binary.Operator;
                    expr.Kind = ValueKind.Binary;
                    expr.Left = FromNode(binary.Left, level + 1);
                    expr.Right = FromNode(binary.Right, level + 1);
                    break;
                case ListItemExpr item:
                    expr.Kind = ValueKind.ListItem;
                    expr.Left = FromNode(item.Index, level + 1);
                    expr.Right = FromNode(item.List, level + 1);
                    break;
                case ListLengthExpr length:
                    expr.Kind = ValueKind.ListLength;
                    expr.Left = FromNode(length.Operand, level + 1);
                    break;
                case ListContainsExpr contains:
                    expr.Kind = ValueKind.ListContains;
                    expr.Left = FromNode(contains.List, level + 1);
                    expr.Right = FromNode(contains.Item, level + 1);
                    break;
            }

            return expr;
        }

        public static ValueExpr FromTokens(string[] tokens, int start) {
            return FromNode(ExprParser.Parse(tokens, start, BlockRules.MaxExpressionDepth));
        }

        public static ValueExpr Raw(string text) {
            var expr = new ValueExpr();
            expr.Leaf.Text = text;
            return expr;
        }

        public ValueExpr Clone() => Clone(0);

        public ValueExpr Clone(int level) {
            var copy = new ValueExpr(level) {
                Kind = Kind,
                Operator = Operator
            };

            copy.Leaf.Text = Leaf.Text;

            if (Kind != ValueKind.Simple) {
                copy.Left = Left?.Clone(level + 1);
                copy.Right = Right?.Clone(level + 1);
            }

            return copy;
        }
    }
}
