using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MineScript;

namespace DuszaTake3.Blocks
{
    public partial class ValueExpr : ObservableObject
    {
        public int Level { get; }

        public ValueExpr? Left { get; private set; }
        public ValueExpr? Right { get; private set; }
        public Operand Leaf { get; } = new();
        public bool AcceptsCall { get; set; }

        private CallBlock? _call;

        public CallBlock? Call {
            get => _call;
            private set {
                if (_call == value) return;

                _call = value;
                OnPropertyChanged(nameof(Call));
                OnPropertyChanged(nameof(IsCall));
                OnPropertyChanged(nameof(FirstChild));
                OnPropertyChanged(nameof(SecondChild));
                OnPropertyChanged(nameof(Depth));
            }
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Prefix))]
        [NotifyPropertyChangedFor(nameof(IsBinary))]
        [NotifyPropertyChangedFor(nameof(IsUnary))]
        [NotifyPropertyChangedFor(nameof(IsLeaf))]
        [NotifyPropertyChangedFor(nameof(Depth))]
        [NotifyPropertyChangedFor(nameof(FirstChild))]
        [NotifyPropertyChangedFor(nameof(SecondChild))]
        [NotifyPropertyChangedFor(nameof(IsCall))]
        [NotifyPropertyChangedFor(nameof(HasPrefix))]
        [NotifyPropertyChangedFor(nameof(HasMiddle))]
        [NotifyPropertyChangedFor(nameof(Middle))]
        public partial ValueKind Kind { get; set; } = ValueKind.Simple;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Depth))]
        [NotifyPropertyChangedFor(nameof(Prefix))]
        public partial string Operator { get; set; } = "+";

        [ObservableProperty]
        public partial bool IsCollapsed { get; set; }

        [ObservableProperty]
        public partial bool DropTarget { get; set; }

        public ValueExpr(int level = 0) {
            Level = level;

            if (level < BlockRules.MaxExpressionDepth) {
                Left = new ValueExpr(level + 1);
                Right = new ValueExpr(level + 1);
            }
        }

        public bool AllowNegative {
            get => Leaf.AllowNegative;
            set {
                Leaf.AllowNegative = value;
                Left?.AllowNegative = value;
                Right?.AllowNegative = value;
            }
        }

        public bool IsBinary => Kind == ValueKind.Binary;
        public bool IsUnary => Kind == ValueKind.Unary;
        public bool IsLeaf => Kind == ValueKind.Simple;
        public bool IsCall => Kind == ValueKind.Call;
        public bool HasPrefix => Kind == ValueKind.ListItem || Kind == ValueKind.ListLength || Kind == ValueKind.PickRandom || Kind == ValueKind.CheckWall || Kind == ValueKind.List;
        public bool HasMiddle => Kind == ValueKind.ListItem || Kind == ValueKind.ListContains || Kind == ValueKind.PickRandom;
        public string Middle => Kind == ValueKind.ListItem ? "of" : Kind == ValueKind.ListContains ? "contains" : Kind == ValueKind.PickRandom ? "to" : "";
        public ValueExpr? FirstChild => IsLeaf || IsCall || Kind == ValueKind.CheckWall || Kind == ValueKind.List ? null : Left;
        public ValueExpr? SecondChild => IsCall ? null : IsBinary || Kind == ValueKind.ListItem || Kind == ValueKind.ListContains || Kind == ValueKind.PickRandom ? Right : null;

        public int Depth {
            get {
                if (Kind == ValueKind.Simple || Kind == ValueKind.Call || Kind == ValueKind.CheckWall) return 0;

                int left = Left?.Depth ?? 0;
                int right = IsBinary || Kind == ValueKind.ListItem || Kind == ValueKind.ListContains || Kind == ValueKind.PickRandom ? Right?.Depth ?? 0 : 0;
                return 1 + Math.Max(left, right);
            }
        }

        public string Prefix => Kind switch {
            ValueKind.Unary => Operator,
            ValueKind.ListItem => "item",
            ValueKind.ListLength => "length of",
            ValueKind.PickRandom => "pick random",
            ValueKind.CheckWall => "checkWall",
            ValueKind.List => "list",
            _ => ""
        };

        partial void OnKindChanged(ValueKind value) {
            if (value != ValueKind.Simple && value != ValueKind.List && Left == null) Kind = ValueKind.Simple;
        }

        public string ToText() => ExprText.Write(ToNode());

        public ExprNode ToNode() => Kind switch {
            ValueKind.Binary => new BinaryExpr(Operator, ChildNode(Left), ChildNode(Right)),
            ValueKind.Unary => new UnaryExpr(Operator, ChildNode(Left)),
            ValueKind.ListItem => new ListItemExpr(ChildNode(Left), ChildNode(Right)),
            ValueKind.ListLength => new ListLengthExpr(ChildNode(Left)),
            ValueKind.ListContains => new ListContainsExpr(ChildNode(Left), ChildNode(Right)),
            ValueKind.PickRandom => new PickRandomExpr(ChildNode(Left), ChildNode(Right)),
            ValueKind.CheckWall => new CheckWallExpr(),
            ValueKind.Call => new LiteralExpr(Call?.Header ?? ""),
            ValueKind.List => new LiteralExpr(Leaf.Text.Length == 0 ? "list" : Leaf.Text),
            _ => new LiteralExpr(Leaf.ToToken())
        };

        private static ExprNode ChildNode(ValueExpr? child) => child?.ToNode() ?? new LiteralExpr("");

        public static ValueExpr FromNode(ExprNode node, int level = 0) {
            var expr = new ValueExpr(level);

            switch (node)
            {
                case LiteralExpr literal:
                    expr.Leaf.Text = literal.Text;
                    if (literal.Text is "list" or "[]") expr.Kind = ValueKind.List;
                    break;
                case UnaryExpr unary:
                    expr.Kind = ValueKind.Unary;
                    expr.Operator = unary.Operator;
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
                case PickRandomExpr pick:
                    expr.Kind = ValueKind.PickRandom;
                    expr.Left = FromNode(pick.From, level + 1);
                    expr.Right = FromNode(pick.To, level + 1);
                    break;
                case CheckWallExpr:
                    expr.Kind = ValueKind.CheckWall;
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
                Operator = Operator,
                IsCollapsed = IsCollapsed
            };

            copy.Leaf.Text = Leaf.Text;
            if (Call != null) copy.SetCall((CallBlock)Call.Clone());

            copy.Kind = Kind;

            if (Kind != ValueKind.Simple && Kind != ValueKind.Call) {
                copy.Left = Left?.Clone(level + 1);
                copy.Right = Right?.Clone(level + 1);
            }

            return copy;
        }

        public void CopyFrom(ValueExpr source) {
            ValueExpr copy = source.Clone(Level);

            ClearCall();
            Left = copy.Left;
            Right = copy.Right;
            Operator = copy.Operator;
            Leaf.Text = copy.Leaf.Text;
            if (copy.Call != null) SetCall(copy.Call);
            Kind = copy.Kind;

            if (!AllowNegative) {
                Left?.AllowNegative = false;
                Right?.AllowNegative = false;
            }

            OnPropertyChanged(nameof(FirstChild));
            OnPropertyChanged(nameof(SecondChild));
        }

        public void SetCall(CallBlock call) {
            ClearCall();
            Call = call;
            call.Expression = this;
            Kind = ValueKind.Call;
        }

        public void ClearCall() {
            if (_call == null) return;

            _call.Expression = null;
            Call = null;
            if (Kind == ValueKind.Call) Kind = ValueKind.Simple;
        }
    }
}
