using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public partial class ValueExpr : ObservableObject
    {
        public static ValueKind[] AllKinds { get; } = { ValueKind.Simple, ValueKind.Binary, ValueKind.Not, ValueKind.IsThere, ValueKind.GetStat };

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Prefix))]
        [NotifyPropertyChangedFor(nameof(IsBinary))]
        public partial ValueKind Kind { get; set; } = ValueKind.Simple;

        [ObservableProperty]
        public partial string Operator { get; set; } = "+";

        public Operand Left { get; } = new();
        public Operand Right { get; } = new();

        public bool IsBinary => Kind == ValueKind.Binary;

        public string Prefix => Kind switch {
            ValueKind.Not => "not",
            ValueKind.IsThere => "isThere",
            _ => ""
        };

        public string ToText() {
            switch (Kind) {
                case ValueKind.Not: return "not " + Left.ToToken();
                case ValueKind.IsThere: return "isThere " + Left.ToToken();
                case ValueKind.GetStat: return "getStat " + Left.ToToken();
                case ValueKind.Binary: return Left.ToToken() + " " + Operator + " " + Right.ToToken();
                default: return Left.ToToken();
            }
        }

        public static ValueExpr FromTokens(string[] t, int start) {
            var expr = new ValueExpr();
            int count = t.Length - start;

            if (count == 3) {
                expr.Kind = ValueKind.Binary;
                expr.Left.Text = t[start];
                expr.Operator = t[start + 1];
                expr.Right.Text = t[start + 2];
            } else if (count == 2) {
                expr.Kind = t[start] == "not" ? ValueKind.Not : ValueKind.IsThere;
                expr.Left.Text = t[start + 1];
            } else {
                expr.Left.Text = t[start];
            }

            return expr;
        }

        public ValueExpr Clone() {
            var copy = new ValueExpr { Kind = Kind, Operator = Operator };
            copy.Left.Text = Left.Text;
            copy.Right.Text = Right.Text;
            return copy;
        }
    }
}
